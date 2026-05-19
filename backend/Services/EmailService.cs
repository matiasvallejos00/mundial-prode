using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MundialProde.Services
{
    public interface IEmailService
    {
        Task SendWelcomeAsync(string toEmail, string username);
        Task SendReminderAsync(string toEmail, string username, string matchInfo, DateTime kickoff);
        Task SendJoinRequestNotificationAsync(string ownerEmail, string ownerUsername,
            string requesterUsername, string tournamentName, string code);
        Task SendJoinRequestResultAsync(string toEmail, string username,
            string tournamentName, int tournamentId, bool approved, string? note);
        Task SendMatchDaySummaryAsync(string toEmail, string username,
            string tournamentName, int tournamentId,
            List<MatchSummaryItem> matches, int pointsEarnedToday,
            int totalPoints, int position, int totalMembers,
            List<LeaderboardEntry> leaderboard);
    }

    public record MatchSummaryItem(
        string HomeTeam, string HomeFlag, string AwayTeam, string AwayFlag,
        int HomeScore, int AwayScore,
        int? PredHomeScore, int? PredAwayScore, string? PredAdvancement,
        int PointsEarned, bool HadPrediction, string Stage);

    public record LeaderboardEntry(int Position, string Username, int TotalPoints, bool IsCurrentUser);

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;
        private readonly HttpClient _http;

        // Which provider to use
        private string Provider => _config["Email:Provider"] ?? "resend"; // "resend" | "smtp"
        private string ResendApiKey => _config["Email:ResendApiKey"] ?? "";
        private string FromAddress => _config["Email:From"] ?? "prode@mundial2026.com";
        private string FromName => "Prode Mundial 2026 ⚽";
        private string AppUrl => _config["App:Url"] ?? "http://localhost:3000";

        public EmailService(IConfiguration config, ILogger<EmailService> logger, IHttpClientFactory httpFactory)
        {
            _config = config;
            _logger = logger;
            _http = httpFactory.CreateClient("resend");
        }

        // ── Core send via Resend API ─────────────────────────────────────────
        private async Task SendAsync(string toEmail, string subject, string html)
        {
            if (Provider == "resend")
                await SendViaResendAsync(toEmail, subject, html);
            else
                await SendViaSmtpAsync(toEmail, subject, html);
        }

        private async Task SendViaResendAsync(string toEmail, string subject, string html)
        {
            if (string.IsNullOrEmpty(ResendApiKey) || ResendApiKey == "re_TU_API_KEY_AQUI")
            {
                _logger.LogWarning("Resend API key no configurada. Email a {email} no enviado: {subject}", toEmail, subject);
                return;
            }

            try
            {
                var payload = new
                {
                    from = $"{FromName} <{FromAddress}>",
                    to = new[] { toEmail },
                    subject,
                    html
                };

                var req = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ResendApiKey);
                req.Content = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8, "application/json");

                var res = await _http.SendAsync(req);
                var body = await res.Content.ReadAsStringAsync();

                if (res.IsSuccessStatusCode)
                    _logger.LogInformation("Email enviado via Resend a {email}: {subject}", toEmail, subject);
                else
                    _logger.LogError("Resend error {status}: {body}", res.StatusCode, body);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enviando email via Resend a {email}", toEmail);
            }
        }

        private async Task SendViaSmtpAsync(string toEmail, string subject, string html)
        {
            // Fallback SMTP
            try
            {
                using var client = new System.Net.Mail.SmtpClient(
                    _config["Email:SmtpHost"] ?? "smtp.gmail.com",
                    int.Parse(_config["Email:SmtpPort"] ?? "587"))
                {
                    EnableSsl = true,
                    Credentials = new System.Net.NetworkCredential(
                        _config["Email:Username"] ?? "",
                        _config["Email:Password"] ?? "")
                };
                var msg = new System.Net.Mail.MailMessage
                {
                    From = new System.Net.Mail.MailAddress(FromAddress, FromName),
                    Subject = subject, Body = html, IsBodyHtml = true
                };
                msg.To.Add(toEmail);
                await client.SendMailAsync(msg);
                _logger.LogInformation("Email enviado via SMTP a {email}: {subject}", toEmail, subject);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enviando email via SMTP a {email}", toEmail);
            }
        }

        // ── HTML base template ───────────────────────────────────────────────
        private string Wrap(string body) => $@"<!DOCTYPE html>
<html><head><meta charset='UTF-8'><meta name='viewport' content='width=device-width,initial-scale=1'>
<style>
  body{{margin:0;padding:0;background:#0A0E14;font-family:Arial,sans-serif;color:#F0F4F8;}}
  .wrap{{max-width:600px;margin:0 auto;background:#121820;border-radius:12px;overflow:hidden;}}
  .header{{background:linear-gradient(135deg,#1A6B3C,#0F4A28);padding:32px;text-align:center;}}
  .icon{{font-size:44px;margin-bottom:8px;}}
  .title{{color:#F5C842;font-size:28px;font-weight:900;letter-spacing:3px;margin:0;}}
  .subtitle{{color:rgba(255,255,255,.7);font-size:13px;margin-top:4px;}}
  .body{{padding:28px 32px;}}
  .highlight{{color:#F5C842;font-weight:700;}}
  .btn{{display:inline-block;background:#F5C842;color:#0A0E14;padding:13px 28px;border-radius:8px;font-weight:800;text-decoration:none;font-size:15px;margin:16px 0;}}
  .card{{background:#1C2430;border-radius:10px;padding:16px 20px;margin:12px 0;border-left:4px solid #F5C842;}}
  .match-row{{background:#1C2430;border-radius:8px;padding:12px 16px;margin:6px 0;display:flex;align-items:center;gap:12px;}}
  .score{{font-size:20px;font-weight:900;color:#F5C842;min-width:50px;text-align:center;}}
  .pts-badge{{background:rgba(245,200,66,.15);color:#F5C842;padding:3px 10px;border-radius:20px;font-size:12px;font-weight:700;white-space:nowrap;}}
  .pts-zero{{background:rgba(136,153,170,.1);color:#8899AA;padding:3px 10px;border-radius:20px;font-size:12px;}}
  .lb-row{{display:flex;align-items:center;gap:12px;padding:8px 12px;border-radius:6px;margin:4px 0;}}
  .lb-me{{background:rgba(245,200,66,.08);border:1px solid rgba(245,200,66,.2);}}
  .lb-pos{{font-weight:900;color:#8899AA;width:30px;font-size:14px;}}
  .lb-name{{flex:1;font-weight:600;}}
  .lb-pts{{font-weight:900;color:#F5C842;}}
  .divider{{border:none;border-top:1px solid #1C2430;margin:20px 0;}}
  .stat-grid{{display:grid;grid-template-columns:1fr 1fr 1fr;gap:10px;margin:16px 0;}}
  .stat-box{{background:#1C2430;border-radius:8px;padding:14px;text-align:center;}}
  .stat-num{{font-size:30px;font-weight:900;color:#F5C842;}}
  .stat-label{{font-size:11px;color:#8899AA;margin-top:4px;text-transform:uppercase;}}
  .footer{{background:#0A0E14;padding:16px 32px;text-align:center;color:#2D3A4A;font-size:11px;}}
  .no-pred{{border-left-color:#E63946;}}
</style></head>
<body><div class='wrap'>{body}<div class='footer'>⚽ Prode Mundial 2026 · USA · Canadá · México<br>
<a href='{AppUrl}' style='color:#2D3A4A'>Ir a la app</a></div></div></body></html>";

        // ── Email templates ──────────────────────────────────────────────────

        public async Task SendWelcomeAsync(string toEmail, string username)
        {
            var html = Wrap($@"
<div class='header'>
  <div class='icon'>🏆</div>
  <p class='title'>BIENVENIDO AL PRODE</p>
  <p class='subtitle'>Mundial FIFA 2026 · USA · Canadá · México</p>
</div>
<div class='body'>
  <p>¡Hola <span class='highlight'>{username}</span>! 👋</p>
  <p style='color:#8899AA;margin:12px 0'>Ya sos parte del Prode Mundial 2026. Empezá a pronosticar todos los partidos y competí con tus amigos.</p>
  <ul style='color:#F0F4F8;line-height:2.4;padding-left:20px;margin:16px 0'>
    <li>⚽ Pronosticá <strong>todos los partidos</strong> — Grupos hasta la Final</li>
    <li>🏆 Creá torneos privados con tus amigos</li>
    <li>🔑 Uníte a torneos con un código de invitación</li>
    <li>📊 Ranking en tiempo real con puntos automáticos</li>
    <li>📧 Te avisamos antes de cada partido para no perder ningún pronóstico</li>
  </ul>
  <div style='text-align:center;margin:24px 0'>
    <a class='btn' href='{AppUrl}'>⚡ Empezar a jugar</a>
  </div>
  <div class='card' style='border-left-color:#2D6BE4'>
    <p style='margin:0;font-size:13px;color:#8899AA'>
      💡 <strong style='color:#F0F4F8'>Tip:</strong> Creá un torneo, compartí el código con tus amigos y que empiece la competencia. 
      Los puntos se calculan automáticamente cuando termina cada partido.
    </p>
  </div>
</div>");
            await SendAsync(toEmail, "⚽ ¡Bienvenido al Prode Mundial 2026!", html);
        }

        public async Task SendReminderAsync(string toEmail, string username, string matchInfo, DateTime kickoff)
        {
            var localTime = kickoff.ToString("dddd dd 'de' MMMM, HH:mm", new System.Globalization.CultureInfo("es-AR"));
            var html = Wrap($@"
<div class='header'>
  <div class='icon'>⏰</div>
  <p class='title'>¡PARTIDO EN BREVE!</p>
  <p class='subtitle'>No te olvides de poner tu pronóstico</p>
</div>
<div class='body'>
  <p>Hola <span class='highlight'>{username}</span>,</p>
  <p style='color:#8899AA;margin:12px 0'>Está por arrancar un partido y <strong style='color:#E63946'>todavía no pusiste tu pronóstico</strong>.</p>
  <div class='card'>
    <p style='margin:0;font-size:18px;font-weight:bold;color:#F5C842'>🏟️ {matchInfo}</p>
    <p style='margin:8px 0 0;color:#8899AA;font-size:14px'>⏰ {localTime} hs</p>
    <p style='margin:4px 0 0;color:#E63946;font-size:13px'>⚠️ Sin pronóstico = 0 puntos, ¡no pierdas la oportunidad!</p>
  </div>
  <div style='text-align:center;margin:20px 0'>
    <a class='btn' href='{AppUrl}'>⚡ Poner mi pronóstico ahora</a>
  </div>
  <p style='font-size:12px;color:#8899AA;text-align:center'>Para dejar de recibir recordatorios, desactivá las notificaciones desde tu perfil.</p>
</div>");
            await SendAsync(toEmail, $"⏰ {matchInfo} — ¡Poné tu pronóstico!", html);
        }

        public async Task SendJoinRequestNotificationAsync(string ownerEmail, string ownerUsername,
            string requesterUsername, string tournamentName, string code)
        {
            var html = Wrap($@"
<div class='header'>
  <div class='icon'>🙋</div>
  <p class='title'>SOLICITUD DE INGRESO</p>
  <p class='subtitle'>{tournamentName}</p>
</div>
<div class='body'>
  <p>Hola <span class='highlight'>{ownerUsername}</span>,</p>
  <p style='margin:12px 0'><span class='highlight'>{requesterUsername}</span> quiere unirse a tu torneo <span class='highlight'>{tournamentName}</span>.</p>
  <div style='text-align:center;margin:20px 0'>
    <a class='btn' href='{AppUrl}'>Revisar solicitud</a>
  </div>
</div>");
            await SendAsync(ownerEmail, $"🙋 {requesterUsername} quiere unirse a {tournamentName}", html);
        }

        public async Task SendJoinRequestResultAsync(string toEmail, string username,
            string tournamentName, int tournamentId, bool approved, string? note)
        {
            var icon = approved ? "✅" : "❌";
            var status = approved ? "APROBADA" : "RECHAZADA";
            var color = approved ? "#4CD98A" : "#E63946";
            var html = Wrap($@"
<div class='header'>
  <div class='icon'>{icon}</div>
  <p class='title'>SOLICITUD {status}</p>
  <p class='subtitle'>{tournamentName}</p>
</div>
<div class='body'>
  <p>Hola <span class='highlight'>{username}</span>,</p>
  <p style='margin:12px 0'>Tu solicitud para unirte a <span class='highlight'>{tournamentName}</span> fue <strong style='color:{color}'>{status.ToLower()}</strong>.</p>
  {(note != null ? $"<div class='card' style='border-left-color:#8899AA'><p style='margin:0;color:#8899AA;font-style:italic'>💬 \"{note}\"</p></div>" : "")}
  {(approved ? $"<div style='text-align:center;margin:20px 0'><a class='btn' href='{AppUrl}'>Ir al torneo</a></div>" : "")}
</div>");
            await SendAsync(toEmail, $"{icon} Tu solicitud para {tournamentName} fue {status.ToLower()}", html);
        }

        public async Task SendMatchDaySummaryAsync(string toEmail, string username,
            string tournamentName, int tournamentId,
            List<MatchSummaryItem> matches, int pointsEarnedToday,
            int totalPoints, int position, int totalMembers,
            List<LeaderboardEntry> leaderboard)
        {
            var posLabel = position == 1 ? "🥇 1°" : position == 2 ? "🥈 2°" : position == 3 ? "🥉 3°" : $"#{position}";

            var matchRows = string.Join("", matches.Select(m => {
                var hasPred = m.HadPrediction;
                var predInfo = hasPred
                    ? $"Tu pronóstico: {m.PredHomeScore}–{m.PredAwayScore}"
                    : "Sin pronóstico";
                var ptsEl = hasPred
                    ? (m.PointsEarned > 0 ? $"<span class='pts-badge'>+{m.PointsEarned} pts</span>" : "<span class='pts-zero'>0 pts</span>")
                    : "<span class='pts-zero'>—</span>";
                var rowClass = hasPred ? "match-row" : "match-row no-pred";
                return $@"<div class='{rowClass}'>
  <div style='flex:1'>
    <div style='font-weight:700;font-size:14px'>{m.HomeFlag} {m.HomeTeam} <span class='score'>{m.HomeScore}–{m.AwayScore}</span> {m.AwayTeam} {m.AwayFlag}</div>
    <div style='font-size:12px;color:#8899AA;margin-top:3px'>{predInfo}</div>
  </div>{ptsEl}</div>";
            }));

            var lbRows = string.Join("", leaderboard.Take(10).Select(e => {
                var medal = e.Position switch { 1 => "🥇", 2 => "🥈", 3 => "🥉", _ => $"#{e.Position}" };
                return $@"<div class='lb-row {(e.IsCurrentUser ? "lb-me" : "")}'>
  <div class='lb-pos'>{medal}</div>
  <div class='lb-name'>{e.Username}{(e.IsCurrentUser ? " <strong style='color:#F5C842'>(vos)</strong>" : "")}</div>
  <div class='lb-pts'>{e.TotalPoints} pts</div>
</div>";
            }));

            var html = Wrap($@"
<div class='header'>
  <div class='icon'>📊</div>
  <p class='title'>RESUMEN DE FECHA</p>
  <p class='subtitle'>{tournamentName}</p>
</div>
<div class='body'>
  <p>Hola <span class='highlight'>{username}</span>, así te fue hoy en <span class='highlight'>{tournamentName}</span>:</p>
  <div class='stat-grid'>
    <div class='stat-box'>
      <div class='stat-num' style='color:{(pointsEarnedToday>0?"#F5C842":"#8899AA")}'>+{pointsEarnedToday}</div>
      <div class='stat-label'>Puntos hoy</div>
    </div>
    <div class='stat-box'>
      <div class='stat-num'>{totalPoints}</div>
      <div class='stat-label'>Total acumulado</div>
    </div>
    <div class='stat-box'>
      <div class='stat-num' style='font-size:20px'>{posLabel}</div>
      <div class='stat-label'>de {totalMembers} jugadores</div>
    </div>
  </div>
  <hr class='divider'>
  <p style='font-size:12px;font-weight:700;color:#8899AA;letter-spacing:1px;margin-bottom:8px'>PARTIDOS DE HOY</p>
  {matchRows}
  <hr class='divider'>
  <p style='font-size:12px;font-weight:700;color:#8899AA;letter-spacing:1px;margin-bottom:8px'>TOP 10 — {tournamentName.ToUpper()}</p>
  {lbRows}
  <div style='text-align:center;margin-top:20px'>
    <a class='btn' href='{AppUrl}'>Ver ranking completo</a>
  </div>
</div>");
            await SendAsync(toEmail, $"📊 Resumen de fecha — {tournamentName} (+{pointsEarnedToday} pts hoy)", html);
        }
    }
}
