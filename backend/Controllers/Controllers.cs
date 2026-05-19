using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using MundialProde.Services;
using MundialProde.Data;
using MundialProde.Models;
using Microsoft.EntityFrameworkCore;

namespace MundialProde.Controllers
{
    // ─── Auth ─────────────────────────────────────────────────────────────────
    [ApiController, Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _svc;
        public AuthController(IAuthService svc) { _svc = svc; }

        public record RegisterDto(string Username, string Email, string Password);
        public record LoginDto(string Email, string Password);
        public record UpdateNotifDto(bool EmailNotifications, bool EmailMatchDaySummary);

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            var (ok, token, err) = await _svc.RegisterAsync(dto.Username, dto.Email, dto.Password);
            return ok ? Ok(new { token }) : BadRequest(new { error = err });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var (ok, token, err) = await _svc.LoginAsync(dto.Email, dto.Password);
            return ok ? Ok(new { token }) : Unauthorized(new { error = err });
        }

        [Authorize, HttpGet("me")]
        public async Task<IActionResult> Me()
        {
            var uid = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var u = await _svc.GetUserByIdAsync(uid);
            if (u == null) return NotFound();
            return Ok(new { u.Id, u.Username, u.Email, u.AvatarUrl, u.IsSuperUser, u.EmailNotifications, u.EmailMatchDaySummary });
        }

        [Authorize, HttpPut("notifications")]
        public async Task<IActionResult> UpdateNotifications([FromBody] UpdateNotifDto dto)
        {
            var uid = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            await _svc.UpdateNotificationPreferenceAsync(uid, dto.EmailNotifications, dto.EmailMatchDaySummary);
            return Ok(new { message = "Preferencias actualizadas" });
        }
    }

    // ─── Matches ──────────────────────────────────────────────────────────────
    [ApiController, Route("api/[controller]")]
    public class MatchesController : ControllerBase
    {
        private readonly IMatchService _svc;
        private readonly AppDbContext _db;
        public MatchesController(IMatchService svc, AppDbContext db) { _svc = svc; _db = db; }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? stage, [FromQuery] string? group)
            => Ok((await _svc.GetMatchesAsync(stage, group)).Select(MapMatch));

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var m = await _svc.GetMatchAsync(id);
            return m == null ? NotFound() : Ok(MapMatch(m));
        }

        public record UpdateResultDto(int HomeScore, int AwayScore, string? DecidedBy);
        public record RescheduleDto(DateTime NewTime, string? Reason);
        public record SuspendDto(string Reason);
        public record AssignTeamsDto(int? HomeTeamId, int? AwayTeamId);

        [Authorize, HttpPut("{id}/result")]
        public async Task<IActionResult> UpdateResult(int id, [FromBody] UpdateResultDto dto)
        {
            try { return Ok(MapMatch(await _svc.UpdateMatchResultAsync(id, dto.HomeScore, dto.AwayScore, dto.DecidedBy))); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [Authorize, HttpPut("{id}/reschedule")]
        public async Task<IActionResult> Reschedule(int id, [FromBody] RescheduleDto dto)
        {
            try { return Ok(MapMatch(await _svc.RescheduleMatchAsync(id, dto.NewTime, dto.Reason))); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [Authorize, HttpPut("{id}/suspend")]
        public async Task<IActionResult> Suspend(int id, [FromBody] SuspendDto dto)
        {
            try { return Ok(MapMatch(await _svc.SuspendMatchAsync(id, dto.Reason))); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [Authorize, HttpPut("{id}/reinstate")]
        public async Task<IActionResult> Reinstate(int id)
        {
            try { return Ok(MapMatch(await _svc.ReinstateMatchAsync(id))); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [Authorize, HttpPut("{id}/teams")]
        public async Task<IActionResult> AssignTeams(int id, [FromBody] AssignTeamsDto dto)
        {
            try { return Ok(MapMatch(await _svc.AssignTeamsAsync(id, dto.HomeTeamId, dto.AwayTeamId))); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [Authorize, HttpPut("{id}/live")]
        public async Task<IActionResult> SetLive(int id)
        {
            try { return Ok(MapMatch(await _svc.SetLiveAsync(id))); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpGet("group-standings")]
        public async Task<IActionResult> GroupStandings()
        {
            var teams = await _db.Teams.OrderBy(t => t.Group).ThenBy(t => t.Name).ToListAsync();
            var groupMatches = await _db.Matches
                .Where(m => m.Stage == "GROUP" && m.Status == "FINISHED")
                .ToListAsync();

            var result = new Dictionary<string, object>();
            foreach (var grp in teams.Select(t => t.Group).Distinct().OrderBy(g => g))
            {
                var grpTeams = teams.Where(t => t.Group == grp).ToList();
                var grpMatches = groupMatches.Where(m => m.Group == grp).ToList();

                var standings = grpTeams.Select(team =>
                {
                    var played = grpMatches.Where(m => m.HomeTeamId == team.Id || m.AwayTeamId == team.Id).ToList();
                    int w = 0, d = 0, l = 0, gf = 0, ga = 0;
                    foreach (var m in played)
                    {
                        bool isHome = m.HomeTeamId == team.Id;
                        int myG = isHome ? (m.HomeScore ?? 0) : (m.AwayScore ?? 0);
                        int theirG = isHome ? (m.AwayScore ?? 0) : (m.HomeScore ?? 0);
                        gf += myG; ga += theirG;
                        if (m.Winner == "DRAW") d++;
                        else if ((isHome && m.Winner == "HOME") || (!isHome && m.Winner == "AWAY")) w++;
                        else if (played.Count > 0) l++;
                    }
                    return new
                    {
                        Team = new { team.Id, team.Name, team.Code, team.FlagEmoji, team.LogoUrl },
                        Played = played.Count, W = w, D = d, L = l,
                        GF = gf, GA = ga, GD = gf - ga,
                        Pts = w * 3 + d
                    };
                })
                .OrderByDescending(s => s.Pts).ThenByDescending(s => s.GD).ThenByDescending(s => s.GF)
                .ToList<object>();

                result[grp] = standings;
            }
            return Ok(result);
        }

        private static object MapMatch(Match m) => new
        {
            m.Id, m.MatchNumber, m.Stage, m.Group, m.Status,
            m.HomeScore, m.AwayScore, m.Winner,
            m.ScheduledAt, m.OriginalScheduledAt, m.SuspensionReason,
            m.Venue, m.City, m.RefereeInfo, m.ApiFootballFixtureId, m.LastSyncedAt, m.ApiRawStatus,
            HomeTeam = m.HomeTeam == null ? null : new { m.HomeTeam.Id, m.HomeTeam.Name, m.HomeTeam.Code, m.HomeTeam.FlagEmoji, m.HomeTeam.LogoUrl },
            AwayTeam = m.AwayTeam == null ? null : new { m.AwayTeam.Id, m.AwayTeam.Name, m.AwayTeam.Code, m.AwayTeam.FlagEmoji, m.AwayTeam.LogoUrl }
        };
    }

    // ─── Tournaments ──────────────────────────────────────────────────────────
    [ApiController, Route("api/[controller]"), Authorize]
    public class TournamentsController : ControllerBase
    {
        private readonly ITournamentService _svc;
        private readonly AppDbContext _db;
        private int Uid => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        public TournamentsController(ITournamentService svc, AppDbContext db) { _svc = svc; _db = db; }

        public record CreateDto(string Name, string Description, bool IsPublic = false,
            bool RequiresApproval = false,
            int PointsExactScore = 3, int PointsCorrectResult = 1, int PointsCorrectWinnerKO = 2,
            int PredictionLockMinutes = 60,
            bool EnableExactScore = true, bool EnableCorrectResult = true, bool EnableKOWinner = true);

        public record JoinDto(string Code);

        public record UpdateSettingsDto(int? LockMinutes, bool? RequiresApproval,
            int? PointsExactScore, int? PointsCorrectResult, int? PointsCorrectWinnerKO,
            bool? EnableExactScore, bool? EnableCorrectResult, bool? EnableKOWinner);

        public record ReviewRequestDto(bool Approve, string? Note);

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateDto dto)
        {
            var t = await _svc.CreateTournamentAsync(new CreateTournamentParams(
                dto.Name, dto.Description, Uid, dto.IsPublic, dto.RequiresApproval,
                dto.PointsExactScore, dto.PointsCorrectResult, dto.PointsCorrectWinnerKO,
                dto.PredictionLockMinutes, dto.EnableExactScore, dto.EnableCorrectResult, dto.EnableKOWinner));
            return Ok(MapT(t));
        }

        [HttpPost("join")]
        public async Task<IActionResult> Join([FromBody] JoinDto dto)
        {
            var (ok, err, needsApproval) = await _svc.JoinTournamentAsync(dto.Code, Uid);
            if (!ok) return BadRequest(new { error = err });
            return Ok(new
            {
                message = needsApproval ? "Solicitud enviada. El creador debe aprobarla." : "¡Te uniste al torneo! 🎉",
                needsApproval
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetMine() => Ok((await _svc.GetUserTournamentsAsync(Uid)).Select(MapT));

        [HttpGet("public")]
        public async Task<IActionResult> GetPublic()
        {
            var myIds = await _db.TournamentMembers
                .Where(tm => tm.UserId == Uid)
                .Select(tm => tm.TournamentId)
                .ToListAsync();
            var publicTs = await _db.Tournaments
                .Include(t => t.Members)
                .Where(t => t.IsPublic && !myIds.Contains(t.Id))
                .OrderByDescending(t => t.Id)
                .ToListAsync();
            return Ok(publicTs.Select(MapT));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var t = await _svc.GetTournamentAsync(id);
            return t == null ? NotFound() : Ok(MapT(t));
        }

        [HttpGet("{id}/leaderboard")]
        public async Task<IActionResult> Leaderboard(int id)
        {
            var lb = await _svc.GetLeaderboardAsync(id);
            return Ok(lb.Select((m, i) => new
            {
                Position = i + 1, m.TotalPoints, m.ExactPredictions, m.CorrectResultPredictions,
                User = new { m.User!.Id, m.User.Username, m.User.AvatarUrl }
            }));
        }

        [HttpPut("{id}/settings")]
        public async Task<IActionResult> UpdateSettings(int id, [FromBody] UpdateSettingsDto dto)
        {
            try
            {
                var t = await _svc.UpdateSettingsAsync(id, Uid, new UpdateTournamentSettings(
                    dto.LockMinutes, dto.RequiresApproval,
                    dto.PointsExactScore, dto.PointsCorrectResult, dto.PointsCorrectWinnerKO,
                    dto.EnableExactScore, dto.EnableCorrectResult, dto.EnableKOWinner));
                return Ok(MapT(t));
            }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpGet("{id}/requests")]
        public async Task<IActionResult> GetRequests(int id)
        {
            try
            {
                var reqs = await _svc.GetPendingRequestsAsync(id, Uid);
                return Ok(reqs.Select(r => new
                {
                    r.Id, r.Status, r.RequestedAt,
                    User = new { r.User!.Id, r.User.Username, r.User.Email, r.User.AvatarUrl }
                }));
            }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpPut("requests/{requestId}")]
        public async Task<IActionResult> ReviewRequest(int requestId, [FromBody] ReviewRequestDto dto)
        {
            try
            {
                var req = await _svc.ReviewJoinRequestAsync(requestId, Uid, dto.Approve, dto.Note);
                return Ok(new { req.Id, req.Status, req.ReviewedAt });
            }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpGet("my-join-requests")]
        public async Task<IActionResult> MyJoinRequests()
        {
            var reqs = await _svc.GetUserJoinRequestsAsync(Uid);
            return Ok(reqs.Select(r => new
            {
                r.Id, r.Status, r.RequestedAt, r.ReviewedAt, r.ReviewNote,
                Tournament = new { r.Tournament!.Id, r.Tournament.Name, r.Tournament.Code }
            }));
        }

        [HttpGet("my-stats")]
        public async Task<IActionResult> MyStats() => Ok(await _svc.GetUserTournamentStatsAsync(Uid));

        private static object MapT(Tournament t) => new
        {
            t.Id, t.Name, t.Code, t.Description, t.IsPublic, t.OwnerId,
            t.RequiresApproval, t.PointsExactScore, t.PointsCorrectResult, t.PointsCorrectWinnerKO,
            t.PredictionLockMinutes, t.EnableExactScore, t.EnableCorrectResult, t.EnableKOWinner,
            MemberCount = t.Members.Count
        };
    }

    // ─── Predictions ──────────────────────────────────────────────────────────
    [ApiController, Route("api/[controller]"), Authorize]
    public class PredictionsController : ControllerBase
    {
        private readonly IPredictionService _svc;
        private int Uid => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        public PredictionsController(IPredictionService svc) { _svc = svc; }

        public record SaveDto(int MatchId, int TournamentId, int HomeScore, int AwayScore, string? PredictedWinner);

        [HttpPost]
        public async Task<IActionResult> Save([FromBody] SaveDto dto)
        {
            try
            {
                var p = await _svc.SavePredictionAsync(Uid, dto.MatchId, dto.TournamentId,
                    dto.HomeScore, dto.AwayScore, dto.PredictedWinner);
                return Ok(new { p.Id, p.MatchId, p.TournamentId, p.PredictedHomeScore, p.PredictedAwayScore, p.PredictedWinner, p.PointsEarned, p.IsCalculated });
            }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> GetMine([FromQuery] int tournamentId)
        {
            var preds = await _svc.GetUserPredictionsAsync(Uid, tournamentId);
            return Ok(preds.Select(p => new { p.Id, p.MatchId, p.TournamentId, p.PredictedHomeScore, p.PredictedAwayScore, p.PredictedWinner, p.PointsEarned, p.IsCalculated }));
        }
    }

    // ─── Admin (SuperUser) ────────────────────────────────────────────────────
    [ApiController, Route("api/admin"), Authorize]
    public class AdminController : ControllerBase
    {
        private readonly IAdminService _adminSvc;
        private readonly IMatchService _matchSvc;
        private readonly AppDbContext _db;
        private readonly IFeaturesService _features;
        private int Uid => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        public AdminController(IAdminService adminSvc, IMatchService matchSvc, AppDbContext db, IFeaturesService features)
        { _adminSvc = adminSvc; _matchSvc = matchSvc; _db = db; _features = features; }

        private async Task<bool> IsSuperUser()
        { var u = await _db.Users.FindAsync(Uid); return u?.IsSuperUser == true; }

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        { if (!await IsSuperUser()) return Forbid(); return Ok(await _adminSvc.GetAllUsersAsync()); }

        [HttpGet("tournaments")]
        public async Task<IActionResult> GetTournaments()
        { if (!await IsSuperUser()) return Forbid(); return Ok(await _adminSvc.GetAllTournamentsAsync()); }

        [HttpGet("matches")]
        public async Task<IActionResult> GetAllMatches()
        { if (!await IsSuperUser()) return Forbid(); return Ok(await _adminSvc.GetAllMatchesAsync()); }

        [HttpGet("users/{userId}/predictions")]
        public async Task<IActionResult> GetUserPredictions(int userId)
        { if (!await IsSuperUser()) return Forbid(); return Ok(await _adminSvc.GetUserPredictionsDetailAsync(userId)); }

        public record ResultDto(int HomeScore, int AwayScore, string? DecidedBy);
        public record RescheduleDto(DateTime NewTime, string? Reason);
        public record SuspendDto(string Reason);
        public record AssignDto(int? HomeTeamId, int? AwayTeamId);
        public record SetSuperUserDto(bool IsSuperUser);

        [HttpPut("matches/{id}/result")]
        public async Task<IActionResult> SetResult(int id, [FromBody] ResultDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            try
            {
                var match = await _matchSvc.UpdateMatchResultAsync(id, dto.HomeScore, dto.AwayScore, dto.DecidedBy);
                await AutoAdvanceIfStageCompleteAsync(match.Stage);
                return Ok(match);
            }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpPut("matches/{id}/reschedule")]
        public async Task<IActionResult> Reschedule(int id, [FromBody] RescheduleDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            try { return Ok(await _matchSvc.RescheduleMatchAsync(id, dto.NewTime, dto.Reason)); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpPut("matches/{id}/suspend")]
        public async Task<IActionResult> Suspend(int id, [FromBody] SuspendDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            try { return Ok(await _matchSvc.SuspendMatchAsync(id, dto.Reason)); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpPut("matches/{id}/reinstate")]
        public async Task<IActionResult> Reinstate(int id)
        {
            if (!await IsSuperUser()) return Forbid();
            try { return Ok(await _matchSvc.ReinstateMatchAsync(id)); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpPut("matches/{id}/live")]
        public async Task<IActionResult> SetLive(int id)
        {
            if (!await IsSuperUser()) return Forbid();
            try { return Ok(await _matchSvc.SetLiveAsync(id)); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpPut("matches/{id}/teams")]
        public async Task<IActionResult> AssignTeams(int id, [FromBody] AssignDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            try { return Ok(await _matchSvc.AssignTeamsAsync(id, dto.HomeTeamId, dto.AwayTeamId)); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpGet("features")]
        public async Task<IActionResult> GetFeatures()
        {
            if (!await IsSuperUser()) return Forbid();
            return Ok(new { simulateEnabled = _features.SimulateEnabled });
        }

        public record SetSimulateDto(bool Enabled);

        [HttpPut("features/simulate")]
        public async Task<IActionResult> SetSimulate([FromBody] SetSimulateDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            _features.SetSimulateEnabled(dto.Enabled);
            return Ok(new { simulateEnabled = dto.Enabled, message = dto.Enabled ? "Modo simulación activado" : "Modo simulación desactivado" });
        }

        [HttpPost("matches/{id}/simulate")]
        public async Task<IActionResult> SimulateResult(int id)
        {
            if (!await IsSuperUser()) return Forbid();
            var rng = new Random();
            var home = rng.Next(0, 5);
            var away = rng.Next(0, 5);
            string? decidedBy = null;
            var match = await _db.Matches.FindAsync(id);
            if (match?.Stage != "GROUP" && home == away)
                decidedBy = rng.Next(2) == 0 ? "HOME" : "AWAY";
            try { return Ok(await _matchSvc.UpdateMatchResultAsync(id, home, away, decidedBy)); }
            catch (Exception ex) { return BadRequest(new { error = ex.Message }); }
        }

        [HttpPost("simulate-stage/{stage}")]
        public async Task<IActionResult> SimulateStage(string stage)
        {
            if (!await IsSuperUser()) return Forbid();
            var validStages = new[] { "GROUP", "R16", "QF", "CUARTOS", "SF", "3RD", "FINAL" };
            if (!validStages.Contains(stage.ToUpper()))
                return BadRequest(new { error = $"Fase inválida. Válidas: {string.Join(", ", validStages)}" });

            stage = stage.ToUpper();
            var rng = new Random();
            var isKO = stage != "GROUP";

            // For KO stages, only simulate matches that have both teams assigned
            var matches = await _db.Matches
                .Where(m => m.Stage == stage && m.Status == "SCHEDULED"
                    && (stage == "GROUP" || m.HomeTeamId != null))
                .ToListAsync();

            if (!matches.Any())
                return Ok(new { message = $"No hay partidos de {stage} pendientes para simular" });

            var count = 0;
            foreach (var m in matches)
            {
                var h = rng.Next(0, 5);
                var a = rng.Next(0, 5);
                string? decidedBy = null;
                if (isKO && h == a)
                    decidedBy = rng.Next(2) == 0 ? "HOME" : "AWAY";
                await _matchSvc.UpdateMatchResultAsync(m.Id, h, a, decidedBy);
                count++;
            }

            // Auto-advance: after GROUP → assign qualifiers to R16; after KO → assign winners to next round
            string extra = "";
            if (stage == "GROUP")
                extra = " → " + await AdvanceFromGroupsInternalAsync();
            else if (isKO)
                await AssignKOWinnersAsync(stage);

            return Ok(new { message = $"{count} partidos de {stage} simulados{extra}" });
        }

        // After simulating a KO stage, take the winners and fill the next round slots
        private async Task AssignKOWinnersAsync(string completedStage)
        {
            var nextStage = completedStage switch
            {
                "R16"     => "QF",
                "QF"      => "CUARTOS",
                "CUARTOS" => "SF",
                "SF"      => "FINAL",
                _         => null
            };
            if (nextStage == null) return;

            // Also handle 3RD place: losers of SF
            if (completedStage == "SF")
            {
                var sfMatches = await _db.Matches
                    .Where(m => m.Stage == "SF" && m.Status == "FINISHED")
                    .OrderBy(m => m.MatchNumber)
                    .ToListAsync();

                // 3RD place: losers of each semi
                var thirdMatch = await _db.Matches
                    .Where(m => m.Stage == "3RD")
                    .FirstOrDefaultAsync();

                if (thirdMatch != null && sfMatches.Count >= 2)
                {
                    // Loser of SF1
                    thirdMatch.HomeTeamId = sfMatches[0].Winner == "HOME" ? sfMatches[0].AwayTeamId : sfMatches[0].HomeTeamId;
                    // Loser of SF2
                    thirdMatch.AwayTeamId = sfMatches.Count > 1
                        ? (sfMatches[1].Winner == "HOME" ? sfMatches[1].AwayTeamId : sfMatches[1].HomeTeamId)
                        : null;
                    thirdMatch.Status = "SCHEDULED";
                    await _db.SaveChangesAsync();
                }

                // FINAL: winners of each semi
                var finalMatch = await _db.Matches
                    .Where(m => m.Stage == "FINAL")
                    .FirstOrDefaultAsync();
                if (finalMatch != null && sfMatches.Count >= 2)
                {
                    finalMatch.HomeTeamId = sfMatches[0].Winner == "HOME" ? sfMatches[0].HomeTeamId : sfMatches[0].AwayTeamId;
                    finalMatch.AwayTeamId = sfMatches[1].Winner == "HOME" ? sfMatches[1].HomeTeamId : sfMatches[1].AwayTeamId;
                    finalMatch.Status = "SCHEDULED";
                    await _db.SaveChangesAsync();
                }
            }

            var finishedMatches = await _db.Matches
                .Where(m => m.Stage == completedStage && m.Status == "FINISHED")
                .OrderBy(m => m.MatchNumber)
                .ToListAsync();

            var nextSlots = await _db.Matches
                .Where(m => m.Stage == nextStage && m.HomeTeamId == null)
                .OrderBy(m => m.MatchNumber)
                .ToListAsync();

            for (int i = 0; i < Math.Min(finishedMatches.Count / 2, nextSlots.Count); i++)
            {
                var slot = nextSlots[i];
                var m1 = finishedMatches[i * 2];
                var m2 = i * 2 + 1 < finishedMatches.Count ? finishedMatches[i * 2 + 1] : null;
                slot.HomeTeamId = m1.Winner == "HOME" ? m1.HomeTeamId : m1.AwayTeamId;
                if (m2 != null)
                    slot.AwayTeamId = m2.Winner == "HOME" ? m2.HomeTeamId : m2.AwayTeamId;
            }
            await _db.SaveChangesAsync();
        }

        // For group stage: assign top 2 from each group + 8 best 3rds to R16 slots
        [HttpPost("complete-results/{stage}")]
        public async Task<IActionResult> CompleteResults(string stage)
        {
            if (!await IsSuperUser()) return Forbid();
            var validStages = new[] { "GROUP", "R16", "QF", "CUARTOS", "SF", "3RD", "FINAL" };
            if (!validStages.Contains(stage.ToUpper()))
                return BadRequest(new { error = $"Fase inválida. Válidas: {string.Join(", ", validStages)}" });

            stage = stage.ToUpper();
            var isKO = stage != "GROUP";
            var rng = new Random();

            var matches = await _db.Matches
                .Where(m => m.Stage == stage && m.Status == "SCHEDULED"
                    && (stage == "GROUP" || m.HomeTeamId != null))
                .ToListAsync();

            if (!matches.Any())
                return Ok(new { message = $"No hay partidos de {stage} pendientes para completar" });

            var count = 0;
            foreach (var m in matches)
            {
                var h = rng.Next(0, 5);
                var a = rng.Next(0, 5);
                string? decidedBy = null;
                if (isKO && h == a)
                    decidedBy = rng.Next(2) == 0 ? "HOME" : "AWAY";
                await _matchSvc.UpdateMatchResultAsync(m.Id, h, a, decidedBy);
                count++;
            }
            // Intentionally does NOT call AssignKOWinnersAsync
            return Ok(new { message = $"{count} resultados de {stage} completados (bracket sin avanzar)" });
        }

        [HttpPost("reset-team-flags")]
        public async Task<IActionResult> ResetTeamFlags()
        {
            if (!await IsSuperUser()) return Forbid();
            var logos = new Dictionary<string, string>
            {
                { "MEX", "mx" }, { "RSA", "za" }, { "KOR", "kr" }, { "CZE", "cz" },
                { "CAN", "ca" }, { "BIH", "ba" }, { "QAT", "qa" }, { "SUI", "ch" },
                { "BRA", "br" }, { "MAR", "ma" }, { "HAI", "ht" }, { "SCO", "gb-sct" },
                { "USA", "us" }, { "PAR", "py" }, { "AUS", "au" }, { "TUR", "tr" },
                { "GER", "de" }, { "CUW", "cw" }, { "CIV", "ci" }, { "ECU", "ec" },
                { "NED", "nl" }, { "JPN", "jp" }, { "SWE", "se" }, { "TUN", "tn" },
                { "BEL", "be" }, { "EGY", "eg" }, { "IRN", "ir" }, { "NZL", "nz" },
                { "ESP", "es" }, { "CPV", "cv" }, { "KSA", "sa" }, { "URU", "uy" },
                { "FRA", "fr" }, { "SEN", "sn" }, { "IRQ", "iq" }, { "NOR", "no" },
                { "ARG", "ar" }, { "ALG", "dz" }, { "AUT", "at" }, { "JOR", "jo" },
                { "POR", "pt" }, { "COD", "cd" }, { "UZB", "uz" }, { "COL", "co" },
                { "CRO", "hr" }, { "GHA", "gh" }, { "PAN", "pa" },
                // ENG intentionally omitted — keeps black flag emoji
            };
            var teams = await _db.Teams.ToListAsync();
            int updated = 0;
            foreach (var t in teams)
            {
                if (logos.TryGetValue(t.Code, out var iso2))
                {
                    t.LogoUrl = $"https://flagcdn.com/w80/{iso2}.png";
                    updated++;
                }
            }
            await _db.SaveChangesAsync();
            return Ok(new { message = $"{updated} equipos actualizados con sus banderas" });
        }

        // Called after any result is set: if the stage is now 100% finished, auto-advance bracket
        private async Task AutoAdvanceIfStageCompleteAsync(string stage)
        {
            bool complete;
            if (stage == "GROUP")
                complete = !await _db.Matches.AnyAsync(m => m.Stage == "GROUP"
                    && m.Status != "FINISHED" && m.Status != "SUSPENDED");
            else
                complete = !await _db.Matches.AnyAsync(m => m.Stage == stage
                    && m.HomeTeamId != null && m.Status != "FINISHED" && m.Status != "SUSPENDED");

            if (!complete) return;

            if (stage == "GROUP")
                await AdvanceFromGroupsInternalAsync();
            else
                await AssignKOWinnersAsync(stage);
        }

        // Shared logic: calculate group standings → assign 32 qualifiers to R16 slots
        private async Task<string> AdvanceFromGroupsInternalAsync()
        {
            var finishedGroups = await _db.Matches
                .Where(m => m.Stage == "GROUP" && m.Status == "FINISHED")
                .Include(m => m.HomeTeam).Include(m => m.AwayTeam)
                .ToListAsync();

            if (!finishedGroups.Any()) return "No hay partidos de grupos terminados";

            var teams = await _db.Teams.ToListAsync();
            var standings = new List<(string Group, int TeamId, int Pts, int GD, int GF)>();

            foreach (var grp in teams.Select(t => t.Group).Distinct().OrderBy(g => g))
            {
                var grpTeams = teams.Where(t => t.Group == grp).ToList();
                foreach (var team in grpTeams)
                {
                    var played = finishedGroups.Where(m =>
                        m.HomeTeamId == team.Id || m.AwayTeamId == team.Id).ToList();
                    int pts = 0, gf = 0, ga = 0;
                    foreach (var m in played)
                    {
                        bool isHome = m.HomeTeamId == team.Id;
                        int myG = isHome ? (m.HomeScore ?? 0) : (m.AwayScore ?? 0);
                        int theirG = isHome ? (m.AwayScore ?? 0) : (m.HomeScore ?? 0);
                        gf += myG; ga += theirG;
                        pts += m.Winner == "DRAW" ? 1 : (isHome && m.Winner == "HOME" || !isHome && m.Winner == "AWAY") ? 3 : 0;
                    }
                    standings.Add((grp, team.Id, pts, gf - ga, gf));
                }
            }

            // Top 2 from each group (12 × 2 = 24)
            var qualifiers = new List<int>();
            foreach (var grp in standings.Select(s => s.Group).Distinct().OrderBy(g => g))
            {
                var top2 = standings.Where(s => s.Group == grp)
                    .OrderByDescending(s => s.Pts).ThenByDescending(s => s.GD).ThenByDescending(s => s.GF)
                    .Take(2).Select(s => s.TeamId).ToList();
                qualifiers.AddRange(top2);
            }

            // Best 8 third-placed teams (12 thirds → take 8)
            var thirds = standings.GroupBy(s => s.Group)
                .Select(g => g.OrderByDescending(s => s.Pts).ThenByDescending(s => s.GD).Skip(2).FirstOrDefault())
                .Where(t => t.TeamId != 0).ToList();
            qualifiers.AddRange(thirds.OrderByDescending(t => t.Pts).ThenByDescending(t => t.GD).Take(8).Select(t => t.TeamId));

            // Shuffle into R16 slots
            var rng = new Random();
            var shuffled = qualifiers.OrderBy(_ => rng.Next()).ToList();
            var r16Slots = await _db.Matches
                .Where(m => m.Stage == "R16" && m.HomeTeamId == null)
                .OrderBy(m => m.MatchNumber)
                .ToListAsync();

            for (int i = 0; i < Math.Min(r16Slots.Count, shuffled.Count / 2); i++)
            {
                r16Slots[i].HomeTeamId = shuffled[i * 2];
                if (i * 2 + 1 < shuffled.Count)
                    r16Slots[i].AwayTeamId = shuffled[i * 2 + 1];
            }
            await _db.SaveChangesAsync();
            return $"{qualifiers.Count} equipos clasificados asignados a los 16avos";
        }

        [HttpPost("simulate-advance-groups")]
        public async Task<IActionResult> AdvanceFromGroups()
        {
            if (!await IsSuperUser()) return Forbid();
            var msg = await AdvanceFromGroupsInternalAsync();
            return Ok(new { message = msg });
        }

        [HttpPut("users/{userId}/superuser")]
        public async Task<IActionResult> SetSuperUser(int userId, [FromBody] SetSuperUserDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            var ok = await _adminSvc.SetSuperUserAsync(userId, dto.IsSuperUser, Uid);
            return ok ? Ok(new { message = "Actualizado" }) : BadRequest(new { error = "Error" });
        }

        // Reset match schedule: clears predictions + matches, then reseeds with the official 2026 schedule.
        // WARNING: destroys all predictions. Requires ?confirm=true.
        [HttpPost("reset-match-schedule")]
        public async Task<IActionResult> ResetMatchSchedule([FromQuery] bool confirm = false)
        {
            if (!await IsSuperUser()) return Forbid();
            if (!confirm)
                return BadRequest(new { error = "Pasá ?confirm=true para confirmar. Esto borra TODOS los pronósticos y partidos." });

            // 1. Delete predictions
            var preds = await _db.Predictions.ToListAsync();
            _db.Predictions.RemoveRange(preds);

            // 2. Delete notification logs
            var notifs = await _db.NotificationLogs.ToListAsync();
            _db.NotificationLogs.RemoveRange(notifs);

            // 3. Delete matches
            var matches = await _db.Matches.ToListAsync();
            _db.Matches.RemoveRange(matches);

            // 4. Reset leaderboard points
            var members = await _db.TournamentMembers.ToListAsync();
            foreach (var m in members) { m.TotalPoints = 0; m.ExactPredictions = 0; m.CorrectResultPredictions = 0; }

            await _db.SaveChangesAsync();

            // 5. Reseed matches with new schedule (teams already exist)
            var teams = await _db.Teams.ToListAsync();
            var newMatches = MundialProde.Services.SeedService.BuildMatches(teams);
            _db.Matches.AddRange(newMatches);
            await _db.SaveChangesAsync();

            return Ok(new { message = $"Schedule reseteado: {newMatches.Count} partidos cargados (pronósticos borrados)." });
        }
    }

    // ─── Public Config ────────────────────────────────────────────────────────
    [ApiController, Route("api/[controller]")]
    public class ConfigController : ControllerBase
    {
        private readonly IConfiguration _config;
        public ConfigController(IConfiguration config) { _config = config; }

        [HttpGet]
        public IActionResult Get() => Ok(new
        {
            donateLink = _config["MercadoPago:DonateLink"] ?? ""
        });
    }

    // ─── API-Football Admin ────────────────────────────────────────────────────
    [ApiController, Route("api/admin/apifootball"), Authorize]
    public class ApiFootballAdminController : ControllerBase
    {
        private readonly IApiFootballService _apiSvc;
        private readonly AppDbContext _db;
        private int Uid => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        public ApiFootballAdminController(IApiFootballService apiSvc, AppDbContext db)
        { _apiSvc = apiSvc; _db = db; }

        private async Task<bool> IsSuperUser()
        { var u = await _db.Users.FindAsync(Uid); return u?.IsSuperUser == true; }

        [HttpGet("usage")]
        public async Task<IActionResult> GetUsage()
        {
            if (!await IsSuperUser()) return Forbid();
            var info = await _apiSvc.GetUsageInfoAsync();
            return Ok(new
            {
                info.DateKey, info.UsedToday, info.Limit, info.Remaining, info.CanMakeRequests,
                IsEnabled = _apiSvc.IsEnabled, SafeLimit = 85,
                RecentCalls = info.RecentLogs.Select(l => new
                {
                    l.Endpoint, l.Parameters, l.CalledAt, l.ResponseStatus,
                    l.RemainingFromHeader, l.ErrorMessage
                })
            });
        }

        public record SetApiEnabledDto(bool Enabled);

        [HttpPut("enabled")]
        public async Task<IActionResult> SetEnabled([FromBody] SetApiEnabledDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            _apiSvc.SetEnabled(dto.Enabled);
            return Ok(new { isEnabled = dto.Enabled, message = dto.Enabled ? "API-Football activada" : "API-Football desactivada" });
        }

        [HttpPost("sync-fixtures")]
        public async Task<IActionResult> SyncFixtures([FromQuery] bool force = false)
        {
            if (!await IsSuperUser()) return Forbid();
            return Ok(await _apiSvc.SyncFixturesAsync(force));
        }

        [HttpPost("sync-finished")]
        public async Task<IActionResult> SyncFinished()
        {
            if (!await IsSuperUser()) return Forbid();
            return Ok(await _apiSvc.SyncFinishedMatchesAsync());
        }

        [HttpPost("sync-fixture/{fixtureId}")]
        public async Task<IActionResult> SyncFixture(int fixtureId)
        {
            if (!await IsSuperUser()) return Forbid();
            return Ok(await _apiSvc.SyncSpecificFixtureAsync(fixtureId));
        }

        [HttpGet("unlinked")]
        public async Task<IActionResult> GetUnlinked()
        {
            if (!await IsSuperUser()) return Forbid();
            var unlinked = await _db.Matches
                .Include(m => m.HomeTeam).Include(m => m.AwayTeam)
                .Where(m => m.ApiFootballFixtureId == null && m.HomeTeamId != null)
                .OrderBy(m => m.ScheduledAt)
                .ToListAsync();
            return Ok(unlinked.Select(m => new
            {
                m.Id, m.Stage, m.Group, m.MatchNumber, m.ScheduledAt, m.Status,
                HomeTeam = m.HomeTeam?.Name, AwayTeam = m.AwayTeam?.Name
            }));
        }

        /// GET /api/admin/apifootball/debug-leagues — find correct league IDs (1 req)
        [HttpGet("debug-leagues")]
        public async Task<IActionResult> DebugLeagues()
        {
            if (!await IsSuperUser()) return Forbid();
            var result = await _apiSvc.DebugLeaguesAsync();
            return Ok(result);
        }

        public record LinkDto(int MatchId, int FixtureId);

        [HttpPut("link")]
        public async Task<IActionResult> LinkFixture([FromBody] LinkDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            var match = await _db.Matches.FindAsync(dto.MatchId);
            if (match == null) return NotFound();
            match.ApiFootballFixtureId = dto.FixtureId;
            await _db.SaveChangesAsync();
            var result = await _apiSvc.SyncSpecificFixtureAsync(dto.FixtureId);
            return Ok(new { message = "Vinculado y sincronizado", syncResult = result });
        }
    }

    // ─── Global Leaderboard (all registered users, sum across all tournaments) ──
    [ApiController, Route("api/leaderboard")]
    public class LeaderboardController : ControllerBase
    {
        private readonly AppDbContext _db;
        public LeaderboardController(AppDbContext db) { _db = db; }

        // GET /api/leaderboard/global — all users ranked by total points across all tournaments
        [HttpGet("global")]
        public async Task<IActionResult> Global()
        {
            var members = await _db.TournamentMembers
                .Include(tm => tm.User)
                .ToListAsync();

            // Group by user, sum all tournament points
            var ranked = members
                .GroupBy(tm => tm.UserId)
                .Select(g => new
                {
                    UserId      = g.Key,
                    Username    = g.First().User?.Username ?? "",
                    AvatarUrl   = g.First().User?.AvatarUrl ?? "",
                    TotalPoints = g.Sum(tm => tm.TotalPoints),
                    ExactPredictions    = g.Sum(tm => tm.ExactPredictions),
                    CorrectResults      = g.Sum(tm => tm.CorrectResultPredictions),
                    TournamentsCount    = g.Count()
                })
                .OrderByDescending(x => x.TotalPoints)
                .ThenByDescending(x => x.ExactPredictions)
                .Select((x, i) => new
                {
                    Position = i + 1,
                    x.UserId, x.Username, x.AvatarUrl,
                    x.TotalPoints, x.ExactPredictions,
                    x.CorrectResults, x.TournamentsCount
                })
                .ToList();

            return Ok(ranked);
        }
    }

    // ─── Teams ────────────────────────────────────────────────────────────────
    [ApiController, Route("api/[controller]")]
    public class TeamsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public TeamsController(AppDbContext db) { _db = db; }

        [HttpGet]
        public IActionResult GetAll()
            => Ok(_db.Teams.OrderBy(t => t.Group).ThenBy(t => t.Name).ToList());
    }

    // ─── Admin Teams ──────────────────────────────────────────────────────────
    [ApiController, Route("api/admin/teams"), Authorize]
    public class AdminTeamsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private int Uid => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        public AdminTeamsController(AppDbContext db) { _db = db; }

        private async Task<bool> IsSuperUser()
        { var u = await _db.Users.FindAsync(Uid); return u?.IsSuperUser == true; }

        public record UpdateLogoDto(string LogoUrl, int? ApiFootballId);

        [HttpPut("{id}/logo")]
        public async Task<IActionResult> UpdateLogo(int id, [FromBody] UpdateLogoDto dto)
        {
            if (!await IsSuperUser()) return Forbid();
            var team = await _db.Teams.FindAsync(id);
            if (team == null) return NotFound();
            team.LogoUrl = dto.LogoUrl;
            if (dto.ApiFootballId.HasValue) team.ApiFootballId = dto.ApiFootballId;
            await _db.SaveChangesAsync();
            return Ok(new { team.Id, team.Name, team.Code, team.LogoUrl, team.ApiFootballId });
        }

        // Reset and reseed all teams + matches (WARNING: deletes all predictions!)
        [HttpPost("reset-and-reseed")]
        public async Task<IActionResult> ResetAndReseed([FromServices] ISeedService seedSvc)
        {
            if (!await IsSuperUser()) return Forbid();
            // Delete in order to respect FK constraints
            _db.MatchDaySummaryLogs.RemoveRange(_db.MatchDaySummaryLogs);
            _db.NotificationLogs.RemoveRange(_db.NotificationLogs);
            _db.ApiRequestLogs.RemoveRange(_db.ApiRequestLogs);
            _db.Predictions.RemoveRange(_db.Predictions);
            _db.TournamentMembers.RemoveRange(_db.TournamentMembers);
            _db.JoinRequests.RemoveRange(_db.JoinRequests);
            _db.Tournaments.RemoveRange(_db.Tournaments);
            _db.Matches.RemoveRange(_db.Matches);
            _db.Teams.RemoveRange(_db.Teams);
            await _db.SaveChangesAsync();
            await seedSvc.SeedAsync();
            return Ok(new { message = "Base de datos reiniciada con grupos oficiales del Mundial 2026" });
        }

        // Bulk update all logos from known api-football IDs
        [HttpPost("seed-logos")]
        public async Task<IActionResult> SeedLogos()
        {
            if (!await IsSuperUser()) return Forbid();

            // Known api-football team IDs for World Cup 2026 teams
            var knownIds = new Dictionary<string, (int Id, string Logo)>
            {
                ["USA"] = (1, "https://media.api-sports.io/football/teams/1.png"),
                ["MEX"] = (16, "https://media.api-sports.io/football/teams/16.png"),
                ["CAN"] = (98, "https://media.api-sports.io/football/teams/98.png"),
                ["ARG"] = (26, "https://media.api-sports.io/football/teams/26.png"),
                ["ESP"] = (9, "https://media.api-sports.io/football/teams/9.png"),
                ["BRA"] = (6, "https://media.api-sports.io/football/teams/6.png"),
                ["FRA"] = (2, "https://media.api-sports.io/football/teams/2.png"),
                ["POR"] = (27, "https://media.api-sports.io/football/teams/27.png"),
                ["GER"] = (25, "https://media.api-sports.io/football/teams/25.png"),
                ["ENG"] = (10, "https://media.api-sports.io/football/teams/10.png"),
                ["ITA"] = (768, "https://media.api-sports.io/football/teams/768.png"),
                ["NED"] = (1118, "https://media.api-sports.io/football/teams/1118.png"),
                ["BEL"] = (1, "https://media.api-sports.io/football/teams/4.png"),
                ["CRO"] = (3, "https://media.api-sports.io/football/teams/3.png"),
                ["URU"] = (7, "https://media.api-sports.io/football/teams/7.png"),
                ["COL"] = (6, "https://media.api-sports.io/football/teams/8.png"),
                ["ECU"] = (12, "https://media.api-sports.io/football/teams/12.png"),
                ["SUI"] = (15, "https://media.api-sports.io/football/teams/15.png"),
                ["DEN"] = (21, "https://media.api-sports.io/football/teams/21.png"),
                ["POL"] = (24, "https://media.api-sports.io/football/teams/24.png"),
                ["AUS"] = (25, "https://media.api-sports.io/football/teams/25.png"),
                ["JPN"] = (15, "https://media.api-sports.io/football/teams/15.png"),
                ["KOR"] = (1543, "https://media.api-sports.io/football/teams/1543.png"),
                ["MAR"] = (96, "https://media.api-sports.io/football/teams/96.png"),
                ["SEN"] = (1530, "https://media.api-sports.io/football/teams/1530.png"),
                ["GHA"] = (1527, "https://media.api-sports.io/football/teams/1527.png"),
                ["RSA"] = (1549, "https://media.api-sports.io/football/teams/1549.png"),
                ["JAM"] = (568, "https://media.api-sports.io/football/teams/568.png"),
                ["PAN"] = (503, "https://media.api-sports.io/football/teams/503.png"),
                ["CRC"] = (507, "https://media.api-sports.io/football/teams/507.png"),
                ["IRN"] = (529, "https://media.api-sports.io/football/teams/529.png"),
                ["KSA"] = (523, "https://media.api-sports.io/football/teams/523.png"),
                ["UKR"] = (772, "https://media.api-sports.io/football/teams/772.png"),
                ["TUR"] = (777, "https://media.api-sports.io/football/teams/777.png"),
                ["HUN"] = (769, "https://media.api-sports.io/football/teams/769.png"),
                ["SRB"] = (1651, "https://media.api-sports.io/football/teams/1651.png"),
                ["CHI"] = (5, "https://media.api-sports.io/football/teams/5.png"),
                ["VEN"] = (706, "https://media.api-sports.io/football/teams/706.png"),
                ["BOL"] = (701, "https://media.api-sports.io/football/teams/701.png"),
                ["PER"] = (20, "https://media.api-sports.io/football/teams/20.png"),
                ["PAR"] = (703, "https://media.api-sports.io/football/teams/703.png"),
                ["IRQ"] = (1453, "https://media.api-sports.io/football/teams/1453.png"),
                ["KEN"] = (1553, "https://media.api-sports.io/football/teams/1553.png"),
                ["GUI"] = (1567, "https://media.api-sports.io/football/teams/1567.png"),
                ["NZL"] = (1178, "https://media.api-sports.io/football/teams/1178.png"),
                ["COD"] = (1537, "https://media.api-sports.io/football/teams/1537.png"),
                ["THA"] = (1570, "https://media.api-sports.io/football/teams/1570.png"),
                ["CHN"] = (1543, "https://media.api-sports.io/football/teams/1543.png"),
            };

            var teams = await _db.Teams.ToListAsync();
            int updated = 0;
            foreach (var team in teams)
            {
                if (knownIds.TryGetValue(team.Code, out var info))
                {
                    team.LogoUrl = info.Logo;
                    team.ApiFootballId ??= info.Id;
                    updated++;
                }
            }
            await _db.SaveChangesAsync();
            return Ok(new { message = $"Logos actualizados: {updated}/{teams.Count}" });
        }
    }
}
