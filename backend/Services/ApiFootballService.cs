using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MundialProde.Data;
using MundialProde.Models;

namespace MundialProde.Services
{
    public interface IApiFootballService
    {
        Task<ApiSyncResult> SyncFixturesAsync(bool force = false);
        Task<ApiSyncResult> SyncSpecificFixtureAsync(int fixtureId);
        Task<ApiSyncResult> SyncFinishedMatchesAsync();
        Task<ApiUsageInfo> GetUsageInfoAsync();
        Task<object> DebugLeaguesAsync();
        bool IsEnabled { get; }
        void SetEnabled(bool enabled);
    }

    public record ApiSyncResult(bool Success, string Message, int RequestsUsed, int RequestsRemaining, List<string> Changes);
    public record ApiUsageInfo(int UsedToday, int Limit, int Remaining, bool CanMakeRequests, string DateKey, List<ApiRequestLog> RecentLogs);

    public class ApiFootballService : IApiFootballService
    {
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;
        private readonly ILogger<ApiFootballService> _logger;
        private readonly IPredictionService _predSvc;
        private readonly HttpClient _http;
        
        // Test connectivity on first call
        private bool? _connectivityChecked = null;

        // Runtime override for enable/disable (static so it persists across scoped instances)
        private static bool? s_runtimeEnabled = null;

        private string ApiKey  => _config["ApiFootball:ApiKey"] ?? "";
        private string BaseUrl => _config["ApiFootball:BaseUrl"] ?? "https://v3.football.api-sports.io";
        private string LeagueId => _config["ApiFootball:WorldCupLeagueId"] ?? "1";
        private string Season  => _config["ApiFootball:WorldCupSeason"] ?? "2026";
        private int SafeLimit  => int.Parse(_config["ApiFootball:SafeRequestLimit"] ?? "85");

        public bool IsEnabled =>
            (s_runtimeEnabled ?? bool.Parse(_config["ApiFootball:SyncEnabled"] ?? "true"))
            && !string.IsNullOrEmpty(ApiKey)
            && ApiKey != "TU_API_KEY_AQUI";

        public void SetEnabled(bool enabled) => s_runtimeEnabled = enabled;

        // ── Name mapping: API-Football English name → our Spanish name or code ──
        // API-Football uses English names; our seed data uses Spanish.
        private static readonly Dictionary<string, string> ApiNameToCode = new(StringComparer.OrdinalIgnoreCase)
        {
            // Group A
            ["United States"]     = "USA",
            ["Jamaica"]           = "JAM",
            ["Panama"]            = "PAN",
            ["Morocco"]           = "MAR",
            // Group B
            ["Mexico"]            = "MEX",
            ["Uruguay"]           = "URU",
            ["Iraq"]              = "IRQ",
            ["Ukraine"]           = "UKR",
            // Group C
            ["Canada"]            = "CAN",
            ["Colombia"]          = "COL",
            ["Serbia"]            = "SRB",
            ["Kenya"]             = "KEN",
            // Group D
            ["Argentina"]         = "ARG",
            ["Ecuador"]           = "ECU",
            ["Hungary"]           = "HUN",
            ["Venezuela"]         = "VEN",
            // Group E
            ["Spain"]             = "ESP",
            ["Brazil"]            = "BRA",
            ["Japan"]             = "JPN",
            ["South Africa"]      = "RSA",
            // Group F
            ["France"]            = "FRA",
            ["Portugal"]          = "POR",
            ["Australia"]         = "AUS",
            ["Bolivia"]           = "BOL",
            // Group G
            ["Germany"]           = "GER",
            ["Netherlands"]       = "NED",
            ["Saudi Arabia"]      = "KSA",
            ["Guinea"]            = "GUI",
            // Group H
            ["England"]           = "ENG",
            ["Iran"]              = "IRN",
            ["Chile"]             = "CHI",
            ["Ghana"]             = "GHA",
            // Group I
            ["Belgium"]           = "BEL",
            ["Costa Rica"]        = "CRC",
            ["Turkey"]            = "TUR",
            ["Thailand"]          = "THA",
            // Group J
            ["Italy"]             = "ITA",
            ["Croatia"]           = "CRO",
            ["New Zealand"]       = "NZL",
            ["DR Congo"]          = "COD",
            ["Congo DR"]          = "COD",
            // Group K
            ["Denmark"]           = "DEN",
            ["Senegal"]           = "SEN",
            ["Peru"]              = "PER",
            ["Switzerland"]       = "SUI",
            // Group L
            ["Poland"]            = "POL",
            ["South Korea"]       = "KOR",
            ["Korea Republic"]    = "KOR",
            ["Paraguay"]          = "PAR",
            ["China"]             = "CHN",
            ["China PR"]          = "CHN",
        };

        public ApiFootballService(AppDbContext db, IConfiguration config,
            ILogger<ApiFootballService> logger, IPredictionService predSvc,
            IHttpClientFactory httpFactory)
        {
            _db = db; _config = config; _logger = logger; _predSvc = predSvc;
            _http = httpFactory.CreateClient("apifootball");
        }

        // ── Budget tracking ──────────────────────────────────────────────────
        private string TodayKey => DateTime.UtcNow.ToString("yyyy-MM-dd");

        private async Task<int> GetUsedTodayAsync()
            => await _db.ApiRequestLogs.CountAsync(l => l.DateKey == TodayKey);

        private async Task<bool> CanCallAsync()
        {
            if (!IsEnabled) return false;
            return await GetUsedTodayAsync() < SafeLimit;
        }

        // ── Core HTTP call ───────────────────────────────────────────────────
        private async Task<(bool ok, JsonDocument? doc, int remaining)> CallApiAsync(
            string endpoint, Dictionary<string, string>? qp = null)
        {
            if (!await CanCallAsync())
            {
                _logger.LogWarning("API-Football: límite diario alcanzado, saltando {ep}", endpoint);
                return (false, null, 0);
            }

            var url = BaseUrl + endpoint;
            if (qp?.Count > 0)
                url += "?" + string.Join("&", qp.Select(kv => $"{kv.Key}={Uri.EscapeDataString(kv.Value)}"));

            var log = new ApiRequestLog
            {
                DateKey    = TodayKey,
                Endpoint   = endpoint,
                Parameters = qp == null ? null : string.Join("&", qp.Select(kv => $"{kv.Key}={kv.Value}")),
                CalledAt   = DateTime.UtcNow
            };

            try
            {
                var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Add("x-apisports-key", ApiKey);
                
                _logger.LogDebug("API-Football → {url}", url);
                var res = await _http.SendAsync(req);

                log.ResponseStatus = (int)res.StatusCode;
                if (res.Headers.TryGetValues("x-ratelimit-requests-remaining", out var v))
                    log.RemainingFromHeader = int.TryParse(v.First(), out var r) ? r : -1;

                _db.ApiRequestLogs.Add(log);
                await _db.SaveChangesAsync();

                var body = await res.Content.ReadAsStringAsync();

                if (!res.IsSuccessStatusCode)
                {
                    log.ErrorMessage = $"HTTP {res.StatusCode}: {body[..Math.Min(200, body.Length)]}";
                    _logger.LogError("API-Football HTTP error {s} for {url}: {b}", res.StatusCode, url, log.ErrorMessage);
                    return (false, null, log.RemainingFromHeader);
                }

                var doc = JsonDocument.Parse(body);

                // API-level errors
                if (doc.RootElement.TryGetProperty("errors", out var errors))
                {
                    bool hasError = (errors.ValueKind == JsonValueKind.Object && errors.EnumerateObject().Any())
                                 || (errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0);
                    if (hasError)
                    {
                        log.ErrorMessage = body[..Math.Min(400, body.Length)];
                        _logger.LogError("API-Football error lógico: {e}", log.ErrorMessage);
                        return (false, null, log.RemainingFromHeader);
                    }
                }

                var count = doc.RootElement.TryGetProperty("results", out var r2) ? r2.GetInt32() : -1;
                _logger.LogInformation("API-Football OK [{ep}] results:{n} remaining:{r}",
                    endpoint, count, log.RemainingFromHeader);
                return (true, doc, log.RemainingFromHeader);
            }
            catch (HttpRequestException ex)
            {
                log.ErrorMessage   = $"Error de red: {ex.Message} — Verificá que el contenedor Docker tenga acceso a internet (DNS, HTTPS)";
                log.ResponseStatus = 0;
                _db.ApiRequestLogs.Add(log);
                await _db.SaveChangesAsync();
                _logger.LogError("API-Football NO PUEDE LLEGAR A INTERNET: {msg}. Rebuildeá Docker con: docker compose down && docker compose up --build", ex.Message);
                return (false, null, 0);
            }
            catch (TaskCanceledException ex)
            {
                log.ErrorMessage   = $"Timeout: {ex.Message}";
                log.ResponseStatus = 0;
                _db.ApiRequestLogs.Add(log);
                await _db.SaveChangesAsync();
                _logger.LogError("API-Football TIMEOUT en {url}", url);
                return (false, null, 0);
            }
            catch (Exception ex)
            {
                log.ErrorMessage   = ex.Message;
                log.ResponseStatus = 0;
                _db.ApiRequestLogs.Add(log);
                await _db.SaveChangesAsync();
                _logger.LogError(ex, "API-Football excepción en {url}", url);
                return (false, null, 0);
            }
        }

        // ── Helpers ─────────────────────────────────────────────────────────
        private static string MapApiStatus(string s) => s switch
        {
            "NS"                             => "SCHEDULED",
            "1H" or "2H" or "ET"
                or "HT" or "BT" or "P"      => "LIVE",
            "FT" or "AET" or "PEN"           => "FINISHED",
            "SUSP" or "INT" or "PST"
                or "CANC" or "ABD" or "WO"   => "SUSPENDED",
            _                                => "SCHEDULED"
        };

        private static string MapRound(string round)
        {
            var r = round.ToLower();
            if (r.Contains("group"))                                  return "GROUP";
            if (r.Contains("round of 32") || r.Contains("1/16"))     return "R32";
            if (r.Contains("round of 16") || r.Contains("1/8"))      return "R16";
            if (r.Contains("quarter"))                                return "QF";
            if (r.Contains("semi"))                                   return "SF";
            if (r.Contains("3rd") || r.Contains("third") || r.Contains("place")) return "3RD";
            if (r.Contains("final"))                                  return "FINAL";
            return "GROUP";
        }

        private static string? DetermineWinner(int home, int away, string stage, JsonElement fix)
        {
            // Use the API's winner flags — most reliable for AET/PEN
            try
            {
                var t = fix.GetProperty("teams");
                if (t.GetProperty("home").GetProperty("winner").ValueKind == JsonValueKind.True) return "HOME";
                if (t.GetProperty("away").GetProperty("winner").ValueKind == JsonValueKind.True) return "AWAY";
            }
            catch { }

            if (stage == "GROUP")
                return home > away ? "HOME" : away > home ? "AWAY" : "DRAW";
            if (home > away) return "HOME";
            if (away > home) return "AWAY";
            return null;
        }

        // ── Team matching: API name → local Team record ──────────────────────
        private static Team? MatchTeam(List<Team> teams, int apiId, string apiName)
        {
            // 1. Exact API ID (already linked from a previous sync)
            var byId = teams.FirstOrDefault(x => x.ApiFootballId == apiId);
            if (byId != null) return byId;

            // 2. Known name mapping (EN → code)
            if (ApiNameToCode.TryGetValue(apiName, out var code))
            {
                var byCode = teams.FirstOrDefault(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
                if (byCode != null) return byCode;
            }

            // 3. Partial name match as fallback (handles variants like "Côte d'Ivoire")
            var words = apiName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words.Where(w => w.Length > 3))
            {
                var byName = teams.FirstOrDefault(x =>
                    x.Name.Contains(word, StringComparison.OrdinalIgnoreCase));
                if (byName != null) return byName;
            }

            return null;
        }

        // ────────────────────────────────────────────────────────────────────
        // DEBUG: find the correct league/season IDs (admin only, 1 request)
        // ────────────────────────────────────────────────────────────────────
        public async Task<object> DebugLeaguesAsync()
        {
            if (!IsEnabled) return new { error = "API desactivada" };
            if (!await CanCallAsync()) return new { error = "Límite diario alcanzado" };

            // Try both "World Cup" and "FIFA World Cup"
            var (ok, doc, remaining) = await CallApiAsync("/leagues", new()
            {
                ["type"] = "cup",
                ["season"] = Season
            });

            if (!ok || doc == null) return new { error = "Error de conexión" };

            var leagues = doc.RootElement.GetProperty("response").EnumerateArray()
                .Select(l => new
                {
                    id   = l.GetProperty("league").GetProperty("id").GetInt32(),
                    name = l.GetProperty("league").GetProperty("name").GetString(),
                    country = l.GetProperty("country").GetProperty("name").GetString(),
                    seasons = l.GetProperty("seasons").EnumerateArray()
                        .Where(s => s.GetProperty("year").GetInt32() >= 2025)
                        .Select(s => new {
                            year = s.GetProperty("year").GetInt32(),
                            current = s.GetProperty("current").GetBoolean()
                        }).ToList()
                })
                .Where(l => l.name != null && (
                    l.name.Contains("World", StringComparison.OrdinalIgnoreCase) ||
                    l.country == "World"))
                .OrderBy(l => l.id)
                .ToList();

            return new { remaining, currentLeagueId = LeagueId, leagues };
        }

        // ────────────────────────────────────────────────────────────────────
        // 1. FULL FIXTURE SYNC — 1 request, once per day
        // ────────────────────────────────────────────────────────────────────
        public async Task<ApiSyncResult> SyncFixturesAsync(bool force = false)
        {
            if (!IsEnabled) return Fail("API desactivada o sin key");
            if (!force && !await CanCallAsync()) return Fail("Límite diario alcanzado");

            var changes = new List<string>();
            var (ok, doc, remaining) = await CallApiAsync("/fixtures", new()
            {
                ["league"] = LeagueId,
                ["season"] = Season
            });

            if (!ok || doc == null)
                return Fail($"Error de conexión. Verificá que LeagueId={LeagueId} y Season={Season} sean correctos. Usá /debug-leagues para encontrar el ID correcto.", 1, remaining);

            var fixtures = doc.RootElement.GetProperty("response").EnumerateArray().ToList();

            if (fixtures.Count == 0)
                return Fail($"La API devolvió 0 fixtures para league={LeagueId} season={Season}. Usá el endpoint /debug-leagues para encontrar el ID correcto.", 1, remaining);

            _logger.LogInformation("API-Football: procesando {n} fixtures del Mundial", fixtures.Count);

            var allTeams   = await _db.Teams.ToListAsync();
            var allMatches = await _db.Matches.ToListAsync();
            int linked = 0, updated = 0, logosSaved = 0;

            foreach (var fix in fixtures)
            {
                try
                {
                    var fixtureEl  = fix.GetProperty("fixture");
                    var apiId      = fixtureEl.GetProperty("id").GetInt32();
                    var kickoffRaw = fixtureEl.GetProperty("date").GetString() ?? "";
                    var apiStatus  = fixtureEl.GetProperty("status").GetProperty("short").GetString() ?? "NS";
                    var venue      = SafeStr(fixtureEl, "venue", "name");
                    var city       = SafeStr(fixtureEl, "venue", "city");
                    var referee    = fixtureEl.TryGetProperty("referee", out var rEl) && rEl.ValueKind == JsonValueKind.String
                                    ? rEl.GetString() : null;

                    var teamsEl   = fix.GetProperty("teams");
                    var homeApiId = teamsEl.GetProperty("home").GetProperty("id").GetInt32();
                    var awayApiId = teamsEl.GetProperty("away").GetProperty("id").GetInt32();
                    var homeApiName = teamsEl.GetProperty("home").GetProperty("name").GetString() ?? "";
                    var awayApiName = teamsEl.GetProperty("away").GetProperty("name").GetString() ?? "";
                    var homeLogo  = teamsEl.GetProperty("home").GetProperty("logo").GetString();
                    var awayLogo  = teamsEl.GetProperty("away").GetProperty("logo").GetString();

                    // Update team logos + API IDs
                    var homeTeam = MatchTeam(allTeams, homeApiId, homeApiName);
                    var awayTeam = MatchTeam(allTeams, awayApiId, awayApiName);

                    if (homeTeam != null)
                    {
                        if (homeTeam.ApiFootballId == null) { homeTeam.ApiFootballId = homeApiId; logosSaved++; }
                        if (homeLogo != null) homeTeam.LogoUrl = homeLogo;
                    }
                    if (awayTeam != null)
                    {
                        if (awayTeam.ApiFootballId == null) { awayTeam.ApiFootballId = awayApiId; logosSaved++; }
                        if (awayLogo != null) awayTeam.LogoUrl = awayLogo;
                    }

                    // Find or match the local match record
                    var match = allMatches.FirstOrDefault(m => m.ApiFootballFixtureId == apiId);
                    if (match == null && homeTeam != null && awayTeam != null)
                    {
                        // Match by both team IDs (group stage: exact pair)
                        match = allMatches.FirstOrDefault(m =>
                            m.ApiFootballFixtureId == null &&
                            m.HomeTeamId == homeTeam.Id &&
                            m.AwayTeamId == awayTeam.Id);
                    }
                    if (match == null && homeTeam != null && awayTeam != null)
                    {
                        // For KO: slot might have TBD teams, match by stage + date approximation
                        var kickoffDate = string.IsNullOrEmpty(kickoffRaw) ? (DateTime?)null
                            : DateTime.Parse(kickoffRaw).ToUniversalTime();
                        var stage = MapRound(fix.GetProperty("league").GetProperty("round").GetString() ?? "");
                        if (kickoffDate.HasValue)
                        {
                            match = allMatches.FirstOrDefault(m =>
                                m.ApiFootballFixtureId == null &&
                                m.Stage == stage &&
                                m.HomeTeamId == null &&
                                Math.Abs((m.ScheduledAt - kickoffDate.Value).TotalHours) < 12);
                        }
                    }

                    if (match == null)
                    {
                        _logger.LogDebug("No se encontró partido local para fixture {id} ({h} vs {a})",
                            apiId, homeApiName, awayApiName);
                        continue;
                    }

                    bool wasLinked = match.ApiFootballFixtureId == apiId;

                    // Always update metadata
                    match.ApiFootballFixtureId = apiId;
                    match.Venue        = venue;
                    match.City         = city;
                    match.RefereeInfo  = referee;
                    match.ApiRawStatus = apiStatus;
                    match.LastSyncedAt = DateTime.UtcNow;

                    // Update kickoff time from API (source of truth)
                    if (!string.IsNullOrEmpty(kickoffRaw))
                        match.ScheduledAt = DateTime.Parse(kickoffRaw).ToUniversalTime();

                    // Assign KO teams if they were TBD
                    if (match.HomeTeamId == null && homeTeam != null) match.HomeTeamId = homeTeam.Id;
                    if (match.AwayTeamId == null && awayTeam != null) match.AwayTeamId = awayTeam.Id;

                    var newStatus = MapApiStatus(apiStatus);

                    // Update status (but never un-finish a match we already have)
                    if (match.Status != "FINISHED")
                        match.Status = newStatus;

                    // Load result if API says it's finished and we don't have it
                    var goalsEl = fix.GetProperty("goals");
                    int? hg = goalsEl.GetProperty("home").ValueKind == JsonValueKind.Number
                              ? goalsEl.GetProperty("home").GetInt32() : null;
                    int? ag = goalsEl.GetProperty("away").ValueKind == JsonValueKind.Number
                              ? goalsEl.GetProperty("away").GetInt32() : null;

                    if (newStatus == "FINISHED" && hg.HasValue && ag.HasValue && match.HomeScore == null)
                    {
                        match.HomeScore    = hg;
                        match.AwayScore    = ag;
                        match.Winner       = DetermineWinner(hg.Value, ag.Value, match.Stage, fix);
                        match.MatchDayDate = match.ScheduledAt.Date;
                        match.Status       = "FINISHED";
                        changes.Add($"Resultado: {homeApiName} {hg}-{ag} {awayApiName}");
                        updated++;
                    }
                    else if (newStatus == "FINISHED" && hg.HasValue && ag.HasValue
                             && match.Status == "FINISHED"
                             && (match.HomeScore != hg || match.AwayScore != ag))
                    {
                        // API has a correction (e.g. after review)
                        match.HomeScore = hg;
                        match.AwayScore = ag;
                        match.Winner    = DetermineWinner(hg.Value, ag.Value, match.Stage, fix);
                        changes.Add($"Resultado corregido: {homeApiName} {hg}-{ag} {awayApiName}");
                        updated++;
                    }

                    if (!wasLinked) linked++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error procesando fixture");
                }
            }

            await _db.SaveChangesAsync();

            // Calculate points for newly finished matches
            var justFinished = await _db.Matches
                .Where(m => m.Status == "FINISHED" && m.HomeScore != null)
                .ToListAsync();
            foreach (var m in justFinished)
                await _predSvc.CalculatePredictionsForMatchAsync(m.Id);

            var msg = $"Sync OK — {fixtures.Count} fixtures, {linked} nuevos vínculos, {updated} resultados, {logosSaved} logos";
            changes.Insert(0, msg);
            return new ApiSyncResult(true, msg, 1, remaining, changes);
        }

        // ────────────────────────────────────────────────────────────────────
        // 2. SINGLE FIXTURE — 1 request, called when match should be finished
        // ────────────────────────────────────────────────────────────────────
        public async Task<ApiSyncResult> SyncSpecificFixtureAsync(int fixtureId)
        {
            if (!IsEnabled) return Fail("API desactivada");
            if (!await CanCallAsync()) return Fail("Límite diario alcanzado");

            var changes = new List<string>();
            var (ok, doc, remaining) = await CallApiAsync("/fixtures", new()
            {
                ["id"] = fixtureId.ToString()
            });

            if (!ok || doc == null) return Fail("Error de conexión", 1, remaining);

            var fixtures = doc.RootElement.GetProperty("response").EnumerateArray().ToList();
            if (!fixtures.Any()) return Fail("Fixture no encontrado", 1, remaining);

            var fix = fixtures[0];
            var match = await _db.Matches
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .FirstOrDefaultAsync(m => m.ApiFootballFixtureId == fixtureId);

            if (match == null)
                return Fail("Partido no vinculado en DB local — ejecutá Sync Fixtures primero", 1, remaining);

            var apiStatus = fix.GetProperty("fixture").GetProperty("status").GetProperty("short").GetString() ?? "NS";
            var newStatus = MapApiStatus(apiStatus);

            match.ApiRawStatus = apiStatus;
            match.LastSyncedAt = DateTime.UtcNow;
            match.Status       = newStatus;

            var goalsEl = fix.GetProperty("goals");
            int? hg = goalsEl.GetProperty("home").ValueKind == JsonValueKind.Number ? goalsEl.GetProperty("home").GetInt32() : null;
            int? ag = goalsEl.GetProperty("away").ValueKind == JsonValueKind.Number ? goalsEl.GetProperty("away").GetInt32() : null;

            if (newStatus == "FINISHED" && hg.HasValue && ag.HasValue)
            {
                match.HomeScore    = hg;
                match.AwayScore    = ag;
                match.Winner       = DetermineWinner(hg.Value, ag.Value, match.Stage, fix);
                match.MatchDayDate = match.ScheduledAt.Date;
                var h = match.HomeTeam?.Name ?? "Local";
                var a = match.AwayTeam?.Name ?? "Visitante";
                changes.Add($"FT: {h} {hg}-{ag} {a} ({apiStatus})");
                _logger.LogInformation("Resultado cargado: {r}", changes.Last());
            }

            await _db.SaveChangesAsync();
            if (match.Status == "FINISHED")
                await _predSvc.CalculatePredictionsForMatchAsync(match.Id);

            var msg = changes.Any() ? "Resultado cargado" : $"Partido aún no terminado ({apiStatus})";
            return new ApiSyncResult(true, msg, 1, remaining, changes);
        }

        // ────────────────────────────────────────────────────────────────────
        // 3. SYNC FINISHED BY DATE — fallback / manual rescue (1 request)
        // ────────────────────────────────────────────────────────────────────
        public async Task<ApiSyncResult> SyncFinishedMatchesAsync()
        {
            if (!IsEnabled) return Fail("API desactivada");
            if (!await CanCallAsync()) return Fail("Límite diario alcanzado");

            var now     = DateTime.UtcNow;
            var pending = await _db.Matches
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .Where(m =>
                    m.Status != "FINISHED" &&
                    m.Status != "SUSPENDED" &&
                    m.ApiFootballFixtureId != null &&
                    m.HomeTeamId != null &&
                    m.ScheduledAt.AddMinutes(120) <= now)
                .OrderBy(m => m.ScheduledAt)
                .Take(8)
                .ToListAsync();

            if (!pending.Any())
                return new ApiSyncResult(true, "No hay partidos pendientes de resultado", 0, 0, new());

            var targetDate = pending.First().ScheduledAt.ToString("yyyy-MM-dd");
            var changes    = new List<string>();

            var (ok, doc, remaining) = await CallApiAsync("/fixtures", new()
            {
                ["league"] = LeagueId,
                ["season"] = Season,
                ["date"]   = targetDate
            });

            if (!ok || doc == null) return Fail("Error de conexión", 1, remaining);

            var apiFixtures = doc.RootElement.GetProperty("response").EnumerateArray()
                .ToDictionary(f => f.GetProperty("fixture").GetProperty("id").GetInt32());

            foreach (var match in pending)
            {
                if (!apiFixtures.TryGetValue(match.ApiFootballFixtureId!.Value, out var fix)) continue;

                var apiStatus = fix.GetProperty("fixture").GetProperty("status").GetProperty("short").GetString() ?? "NS";
                if (MapApiStatus(apiStatus) != "FINISHED") continue;

                var goalsEl = fix.GetProperty("goals");
                int? hg = goalsEl.GetProperty("home").ValueKind == JsonValueKind.Number ? goalsEl.GetProperty("home").GetInt32() : null;
                int? ag = goalsEl.GetProperty("away").ValueKind == JsonValueKind.Number ? goalsEl.GetProperty("away").GetInt32() : null;
                if (!hg.HasValue || !ag.HasValue) continue;

                match.HomeScore    = hg;
                match.AwayScore    = ag;
                match.Status       = "FINISHED";
                match.ApiRawStatus = apiStatus;
                match.Winner       = DetermineWinner(hg.Value, ag.Value, match.Stage, fix);
                match.MatchDayDate = match.ScheduledAt.Date;
                match.LastSyncedAt = DateTime.UtcNow;
                changes.Add($"{match.HomeTeam?.Name} {hg}-{ag} {match.AwayTeam?.Name}");
            }

            await _db.SaveChangesAsync();
            foreach (var m in pending.Where(m => m.Status == "FINISHED"))
                await _predSvc.CalculatePredictionsForMatchAsync(m.Id);

            return new ApiSyncResult(true,
                $"Recuperados {changes.Count} resultados del {targetDate}",
                1, remaining, changes);
        }

        // ── Usage info ───────────────────────────────────────────────────────
        public async Task<ApiUsageInfo> GetUsageInfoAsync()
        {
            var used = await GetUsedTodayAsync();
            var logs = await _db.ApiRequestLogs
                .Where(l => l.DateKey == TodayKey)
                .OrderByDescending(l => l.CalledAt)
                .Take(30)
                .ToListAsync();
            return new ApiUsageInfo(used, 100, SafeLimit - used, used < SafeLimit, TodayKey, logs);
        }

        // ── Helpers ──────────────────────────────────────────────────────────
        private static ApiSyncResult Fail(string msg, int used = 0, int remaining = 0)
            => new(false, msg, used, remaining, new());

        private static string? SafeStr(JsonElement el, string prop1, string prop2)
        {
            try { return el.GetProperty(prop1).GetProperty(prop2).GetString(); }
            catch { return null; }
        }
    }
}
