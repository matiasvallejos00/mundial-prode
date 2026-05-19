using MundialProde.Data;
using Microsoft.EntityFrameworkCore;
using MundialProde.Models;

namespace MundialProde.Services
{
    /// <summary>
    /// API-Football Background Service — estrategia "consultar solo al terminar"
    ///
    /// LÓGICA CENTRAL:
    ///   Cada partido tiene un horario de inicio conocido. Un partido de fútbol
    ///   dura ~105 minutos (90' + ~15' de descuentos/entretiempo).
    ///   En lugar de hacer polling cada N minutos, el servicio:
    ///
    ///   1. Duerme hasta que sea la hora estimada de fin de CADA partido
    ///   2. Cuando llega ese momento, hace UNA sola llamada a la API
    ///   3. Si el partido aún no terminó (descuento largo, etc.) → reintenta
    ///      en 5 minutos (máximo 3 reintentos = 15 min extra)
    ///   4. Nunca llama durante el partido, solo después
    ///
    /// Presupuesto resultante con el Mundial 2026 (máx 8 partidos/día en grupos):
    ///   • 1 req/día   = Sync diario de fixtures (horarios, equipos KO, logos)
    ///   • 1 req/partido terminado = máx 8 en días de grupos
    ///   • Reintentos  = máx 3 extra por partido raro
    ///   • Total worst case día de grupos: 1 + 8 + 0 = 9 requests
    ///   • Total worst case con reintentos: 1 + 8 + (8×2) = 25 requests
    ///   • Días normales (2-3 partidos): 1 + 3 = 4 requests ← muy por debajo de 100
    ///   • Reserva manual admin: ~70 requests/día disponibles
    ///
    /// Tick del servicio: cada 3 MINUTOS (solo para chequear si llegó la hora de algún partido)
    /// </summary>
    public class ApiFootballBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ApiFootballBackgroundService> _logger;

        // Track cuántos reintentos hicimos por cada fixture (para no reintentar infinito)
        private readonly Dictionary<int, int> _retryCount = new();      // fixtureId → retries
        private readonly Dictionary<int, DateTime> _nextRetry = new();  // fixtureId → cuando reintentar

        private DateTime _lastDailySync = DateTime.MinValue;

        // Tiempo estimado de duración de un partido (90' + 15' descuentos + 5' buffer)
        private const int MATCH_DURATION_MINUTES = 110;

        // Si el partido no terminó aún, reintentamos cada N minutos
        private const int RETRY_INTERVAL_MINUTES = 5;
        private const int MAX_RETRIES = 4; // hasta 20 min de gracia extra

        public ApiFootballBackgroundService(IServiceScopeFactory sf, ILogger<ApiFootballBackgroundService> l)
        { _scopeFactory = sf; _logger = l; }

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            _logger.LogInformation("API-Football background: modo 'consultar al terminar' activo");
            // Espera inicial para que la app arranque
            await Task.Delay(TimeSpan.FromSeconds(20), ct);

            while (!ct.IsCancellationRequested)
            {
                try { await TickAsync(); }
                catch (Exception ex) { _logger.LogError(ex, "Error en tick API-Football"); }
                // Tick cada 3 minutos — solo para verificar si algún partido terminó
                await Task.Delay(TimeSpan.FromMinutes(3), ct);
            }
        }

        private async Task TickAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var apiSvc = scope.ServiceProvider.GetRequiredService<IApiFootballService>();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            if (!apiSvc.IsEnabled) return;

            var now = DateTime.UtcNow;

            // ── 1. SYNC DIARIO DE FIXTURES (una vez por día a las 05:00 UTC) ──────
            // Sirve para: actualizar horarios, logos, asignar equipos en fases KO,
            // y linkear nuestros partidos con los IDs de la API.
            if (now.Date > _lastDailySync.Date && now.Hour >= 5)
            {
                _logger.LogInformation("API-Football: sync diario de fixtures");
                var daily = await apiSvc.SyncFixturesAsync(force: false);
                _logger.LogInformation("Sync diario: {msg} — {n} cambios", daily.Message, daily.Changes.Count);
                _lastDailySync = now;
            }

            // ── 2. DETECTAR PARTIDOS QUE DEBERÍAN HABER TERMINADO ────────────────
            // Un partido "debería haber terminado" si:
            //   a) Su kickoff fue hace más de MATCH_DURATION_MINUTES
            //   b) Aún no está marcado como FINISHED en nuestra DB
            //   c) Tiene un ApiFootballFixtureId asignado (puede llamar a la API)
            //   d) No superó el máximo de reintentos
            var matchesToCheck = await db.Matches
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m =>
                    m.Status != "FINISHED" &&
                    m.Status != "SUSPENDED" &&
                    m.ApiFootballFixtureId != null &&
                    m.HomeTeamId != null &&
                    m.ScheduledAt.AddMinutes(MATCH_DURATION_MINUTES) <= now)
                .OrderBy(m => m.ScheduledAt)
                .ToListAsync();

            foreach (var match in matchesToCheck)
            {
                var fixtureId = match.ApiFootballFixtureId!.Value;

                // ¿Ya esperamos reintentar este?
                if (_nextRetry.TryGetValue(fixtureId, out var nextRetryTime) && now < nextRetryTime)
                    continue;

                // ¿Superamos el máximo de reintentos?
                if (_retryCount.TryGetValue(fixtureId, out var retries) && retries >= MAX_RETRIES)
                {
                    _logger.LogWarning("Fixture {id} superó {max} reintentos sin terminar — marcando manualmente si tiene resultado",
                        fixtureId, MAX_RETRIES);
                    // Al llegar al límite, intentamos una última vez y lo dejamos
                    _retryCount.Remove(fixtureId);
                    _nextRetry.Remove(fixtureId);
                }

                var homeName = match.HomeTeam?.Name ?? $"ID:{match.HomeTeamId}";
                var awayName = match.AwayTeam?.Name ?? $"ID:{match.AwayTeamId}";
                _logger.LogInformation("Consultando resultado: {home} vs {away} (fixture {id}, intento {retry})",
                    homeName, awayName, fixtureId,
                    _retryCount.GetValueOrDefault(fixtureId, 0) + 1);

                var result = await apiSvc.SyncSpecificFixtureAsync(fixtureId);

                if (result.Success && result.Changes.Any())
                {
                    // El partido terminó y se actualizó — limpiar tracking
                    _retryCount.Remove(fixtureId);
                    _nextRetry.Remove(fixtureId);
                    _logger.LogInformation("✓ Resultado cargado: {home} vs {away} — {changes}",
                        homeName, awayName, string.Join(", ", result.Changes));
                }
                else if (!result.Success)
                {
                    // Error de API — reintentamos más tarde
                    var attempt = _retryCount.GetValueOrDefault(fixtureId, 0) + 1;
                    _retryCount[fixtureId] = attempt;
                    _nextRetry[fixtureId] = now.AddMinutes(RETRY_INTERVAL_MINUTES);
                    _logger.LogWarning("Fixture {id} no disponible aún (intento {attempt}) — reintento en {min} min",
                        fixtureId, attempt, RETRY_INTERVAL_MINUTES);
                }
                else
                {
                    // API respondió OK pero el partido aún no terminó en su sistema
                    var attempt = _retryCount.GetValueOrDefault(fixtureId, 0) + 1;
                    _retryCount[fixtureId] = attempt;
                    _nextRetry[fixtureId] = now.AddMinutes(RETRY_INTERVAL_MINUTES);
                    _logger.LogInformation("Partido {id} aún no terminado en API (intento {attempt}) — reintento en {min} min",
                        fixtureId, attempt, RETRY_INTERVAL_MINUTES);
                }

                // Pausa entre partidos para no saturar si hay varios a la vez
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }
    }
}
