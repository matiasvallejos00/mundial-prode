using Microsoft.EntityFrameworkCore;
using MundialProde.Data;
using MundialProde.Models;

namespace MundialProde.Services
{
    // ─── Match Service ────────────────────────────────────────────────────────
    public interface IMatchService
    {
        Task<List<Match>> GetMatchesAsync(string? stage = null, string? group = null);
        Task<Match?> GetMatchAsync(int id);
        // Load result (super user)
        Task<Match> UpdateMatchResultAsync(int id, int homeScore, int awayScore, string? decidedBy);
        // Reschedule / suspend
        Task<Match> RescheduleMatchAsync(int id, DateTime newTime, string? reason);
        Task<Match> SuspendMatchAsync(int id, string reason);
        Task<Match> ReinstateMatchAsync(int id);
        // Assign teams to KO placeholder slots
        Task<Match> AssignTeamsAsync(int id, int? homeTeamId, int? awayTeamId);
        // Set status to LIVE
        Task<Match> SetLiveAsync(int id);
    }

    public class MatchService : IMatchService
    {
        private readonly AppDbContext _db;
        private readonly IPredictionService _predSvc;
        public MatchService(AppDbContext db, IPredictionService predSvc) { _db = db; _predSvc = predSvc; }

        public async Task<List<Match>> GetMatchesAsync(string? stage = null, string? group = null)
        {
            var q = _db.Matches.Include(m => m.HomeTeam).Include(m => m.AwayTeam).AsQueryable();
            if (stage != null) q = q.Where(m => m.Stage == stage);
            if (group != null) q = q.Where(m => m.Group == group);
            return await q.OrderBy(m => m.ScheduledAt).ToListAsync();
        }

        public async Task<Match?> GetMatchAsync(int id)
            => await _db.Matches.Include(m => m.HomeTeam).Include(m => m.AwayTeam)
                .FirstOrDefaultAsync(m => m.Id == id);

        public async Task<Match> UpdateMatchResultAsync(int id, int homeScore, int awayScore, string? decidedBy)
        {
            var m = await _db.Matches.FindAsync(id) ?? throw new Exception("Partido no encontrado");
            bool isKO = m.Stage != "GROUP";

            m.HomeScore = homeScore;
            m.AwayScore = awayScore;
            m.Status = "FINISHED";
            m.MatchDayDate = m.ScheduledAt.Date;

            // Determine winner
            if (isKO)
            {
                // In KO, draw in 90' → winner specified via decidedBy ("HOME"/"AWAY")
                if (homeScore > awayScore) m.Winner = "HOME";
                else if (awayScore > homeScore) m.Winner = "AWAY";
                else m.Winner = decidedBy ?? "HOME"; // tie-break: caller specifies winner
            }
            else
            {
                m.Winner = homeScore > awayScore ? "HOME" : awayScore > homeScore ? "AWAY" : "DRAW";
            }

            await _db.SaveChangesAsync();
            await _predSvc.CalculatePredictionsForMatchAsync(id);
            return m;
        }

        public async Task<Match> RescheduleMatchAsync(int id, DateTime newTime, string? reason)
        {
            var m = await _db.Matches.FindAsync(id) ?? throw new Exception("Partido no encontrado");
            if (m.Status == "FINISHED") throw new Exception("El partido ya terminó");
            m.OriginalScheduledAt ??= m.ScheduledAt; // keep original
            m.ScheduledAt = newTime;
            m.SuspensionReason = reason;
            m.Status = "SCHEDULED";
            m.NotificationSent = false; // reset so reminders fire again
            await _db.SaveChangesAsync();
            return m;
        }

        public async Task<Match> SuspendMatchAsync(int id, string reason)
        {
            var m = await _db.Matches.FindAsync(id) ?? throw new Exception("Partido no encontrado");
            m.Status = "SUSPENDED";
            m.SuspensionReason = reason;
            await _db.SaveChangesAsync();
            return m;
        }

        public async Task<Match> ReinstateMatchAsync(int id)
        {
            var m = await _db.Matches.FindAsync(id) ?? throw new Exception("Partido no encontrado");
            m.Status = "SCHEDULED";
            m.SuspensionReason = null;
            await _db.SaveChangesAsync();
            return m;
        }

        public async Task<Match> AssignTeamsAsync(int id, int? homeTeamId, int? awayTeamId)
        {
            var m = await _db.Matches.FindAsync(id) ?? throw new Exception("Partido no encontrado");
            if (homeTeamId.HasValue) m.HomeTeamId = homeTeamId;
            if (awayTeamId.HasValue) m.AwayTeamId = awayTeamId;
            await _db.SaveChangesAsync();
            return await GetMatchAsync(id) ?? m;
        }

        public async Task<Match> SetLiveAsync(int id)
        {
            var m = await _db.Matches.FindAsync(id) ?? throw new Exception("Partido no encontrado");
            m.Status = "LIVE";
            await _db.SaveChangesAsync();
            return m;
        }
    }

    // ─── Tournament Service ───────────────────────────────────────────────────
    public interface ITournamentService
    {
        Task<Tournament> CreateTournamentAsync(CreateTournamentParams p);
        Task<(bool Success, string Error, bool NeedsApproval)> JoinTournamentAsync(string code, int userId);
        Task<List<Tournament>> GetUserTournamentsAsync(int userId);
        Task<Tournament?> GetTournamentAsync(int id);
        Task<List<TournamentMember>> GetLeaderboardAsync(int tournamentId);
        Task<Tournament> UpdateSettingsAsync(int tournamentId, int ownerId, UpdateTournamentSettings s);
        Task<List<JoinRequest>> GetPendingRequestsAsync(int tournamentId, int ownerId);
        Task<JoinRequest> ReviewJoinRequestAsync(int requestId, int ownerId, bool approve, string? note);
        Task<List<object>> GetUserTournamentStatsAsync(int userId);
        Task<List<JoinRequest>> GetUserJoinRequestsAsync(int userId);
    }

    public record CreateTournamentParams(string Name, string Description, int OwnerId, bool IsPublic,
        bool RequiresApproval, int PointsExactScore, int PointsCorrectResult,
        int PointsCorrectWinnerKO, int PredictionLockMinutes,
        bool EnableExactScore, bool EnableCorrectResult, bool EnableKOWinner);

    public record UpdateTournamentSettings(
        int? LockMinutes, bool? RequiresApproval,
        int? PointsExactScore, int? PointsCorrectResult, int? PointsCorrectWinnerKO,
        bool? EnableExactScore, bool? EnableCorrectResult, bool? EnableKOWinner);

    public class TournamentService : ITournamentService
    {
        private readonly AppDbContext _db;
        private readonly IEmailService _emailSvc;
        public TournamentService(AppDbContext db, IEmailService emailSvc) { _db = db; _emailSvc = emailSvc; }

        public async Task<Tournament> CreateTournamentAsync(CreateTournamentParams p)
        {
            var code = GenerateCode();
            while (await _db.Tournaments.AnyAsync(t => t.Code == code)) code = GenerateCode();
            var t = new Tournament
            {
                Name = p.Name, Description = p.Description, OwnerId = p.OwnerId,
                IsPublic = p.IsPublic, RequiresApproval = p.RequiresApproval, Code = code,
                PointsExactScore = p.PointsExactScore, PointsCorrectResult = p.PointsCorrectResult,
                PointsCorrectWinnerKO = p.PointsCorrectWinnerKO, PredictionLockMinutes = p.PredictionLockMinutes,
                EnableExactScore = p.EnableExactScore, EnableCorrectResult = p.EnableCorrectResult,
                EnableKOWinner = p.EnableKOWinner
            };
            _db.Tournaments.Add(t);
            await _db.SaveChangesAsync();
            _db.TournamentMembers.Add(new TournamentMember { TournamentId = t.Id, UserId = p.OwnerId });
            await _db.SaveChangesAsync();
            return t;
        }

        public async Task<(bool Success, string Error, bool NeedsApproval)> JoinTournamentAsync(string code, int userId)
        {
            var t = await _db.Tournaments.Include(t => t.Owner).FirstOrDefaultAsync(t => t.Code == code.ToUpper());
            if (t == null) return (false, "Código de torneo inválido", false);
            if (await _db.TournamentMembers.AnyAsync(tm => tm.TournamentId == t.Id && tm.UserId == userId))
                return (false, "Ya eres miembro de este torneo", false);
            if (await _db.JoinRequests.AnyAsync(jr => jr.TournamentId == t.Id && jr.UserId == userId && jr.Status == "PENDING"))
                return (false, "Ya tenés una solicitud pendiente", false);

            if (t.RequiresApproval)
            {
                _db.JoinRequests.Add(new JoinRequest { TournamentId = t.Id, UserId = userId });
                await _db.SaveChangesAsync();
                var requester = await _db.Users.FindAsync(userId);
                if (requester != null && t.Owner != null)
                    _ = Task.Run(() => _emailSvc.SendJoinRequestNotificationAsync(
                        t.Owner.Email, t.Owner.Username, requester.Username, t.Name, t.Code));
                return (true, "", true);
            }
            _db.TournamentMembers.Add(new TournamentMember { TournamentId = t.Id, UserId = userId });
            await _db.SaveChangesAsync();
            return (true, "", false);
        }

        public async Task<List<Tournament>> GetUserTournamentsAsync(int userId)
            => await _db.Tournaments.Include(t => t.Members)
                .Where(t => t.Members.Any(m => m.UserId == userId)).ToListAsync();

        public async Task<Tournament?> GetTournamentAsync(int id)
            => await _db.Tournaments.Include(t => t.Members).ThenInclude(m => m.User)
                .FirstOrDefaultAsync(t => t.Id == id);

        public async Task<List<TournamentMember>> GetLeaderboardAsync(int tournamentId)
            => await _db.TournamentMembers.Include(tm => tm.User)
                .Where(tm => tm.TournamentId == tournamentId)
                .OrderByDescending(tm => tm.TotalPoints)
                .ThenByDescending(tm => tm.ExactPredictions)
                .ToListAsync();

        public async Task<Tournament> UpdateSettingsAsync(int tournamentId, int ownerId, UpdateTournamentSettings s)
        {
            var t = await _db.Tournaments.FindAsync(tournamentId) ?? throw new Exception("Torneo no encontrado");
            if (t.OwnerId != ownerId) throw new Exception("Solo el creador puede modificar esto");
            if (s.LockMinutes.HasValue) t.PredictionLockMinutes = s.LockMinutes.Value;
            if (s.RequiresApproval.HasValue) t.RequiresApproval = s.RequiresApproval.Value;
            if (s.PointsExactScore.HasValue) t.PointsExactScore = s.PointsExactScore.Value;
            if (s.PointsCorrectResult.HasValue) t.PointsCorrectResult = s.PointsCorrectResult.Value;
            if (s.PointsCorrectWinnerKO.HasValue) t.PointsCorrectWinnerKO = s.PointsCorrectWinnerKO.Value;
            if (s.EnableExactScore.HasValue) t.EnableExactScore = s.EnableExactScore.Value;
            if (s.EnableCorrectResult.HasValue) t.EnableCorrectResult = s.EnableCorrectResult.Value;
            if (s.EnableKOWinner.HasValue) t.EnableKOWinner = s.EnableKOWinner.Value;
            await _db.SaveChangesAsync();
            return t;
        }

        public async Task<List<JoinRequest>> GetPendingRequestsAsync(int tournamentId, int ownerId)
        {
            var t = await _db.Tournaments.FindAsync(tournamentId);
            if (t == null || t.OwnerId != ownerId) throw new Exception("Sin permisos");
            return await _db.JoinRequests.Include(jr => jr.User)
                .Where(jr => jr.TournamentId == tournamentId && jr.Status == "PENDING")
                .OrderBy(jr => jr.RequestedAt).ToListAsync();
        }

        public async Task<JoinRequest> ReviewJoinRequestAsync(int requestId, int ownerId, bool approve, string? note)
        {
            var req = await _db.JoinRequests.Include(jr => jr.Tournament).Include(jr => jr.User)
                .FirstOrDefaultAsync(jr => jr.Id == requestId) ?? throw new Exception("Solicitud no encontrada");
            if (req.Tournament!.OwnerId != ownerId) throw new Exception("Sin permisos");
            if (req.Status != "PENDING") throw new Exception("Ya fue revisada");
            req.Status = approve ? "APPROVED" : "REJECTED";
            req.ReviewedAt = DateTime.UtcNow;
            req.ReviewNote = note;
            if (approve)
                _db.TournamentMembers.Add(new TournamentMember { TournamentId = req.TournamentId, UserId = req.UserId });
            await _db.SaveChangesAsync();
            if (req.User != null)
                _ = Task.Run(() => _emailSvc.SendJoinRequestResultAsync(
                    req.User.Email, req.User.Username, req.Tournament.Name, req.TournamentId, approve, note));
            return req;
        }

        public async Task<List<object>> GetUserTournamentStatsAsync(int userId)
        {
            var memberships = await _db.TournamentMembers.Include(tm => tm.Tournament)
                .Where(tm => tm.UserId == userId).ToListAsync();
            var result = new List<object>();
            foreach (var m in memberships)
            {
                var t = m.Tournament!;
                var predCount = await _db.Predictions.CountAsync(p => p.UserId == userId && p.TournamentId == t.Id);
                var lb = await _db.TournamentMembers.Where(tm2 => tm2.TournamentId == t.Id)
                    .OrderByDescending(tm2 => tm2.TotalPoints).ToListAsync();
                var pos = lb.FindIndex(x => x.UserId == userId) + 1;
                result.Add(new
                {
                    TournamentId = t.Id, TournamentName = t.Name, TournamentCode = t.Code,
                    t.OwnerId, IsOwner = t.OwnerId == userId,
                    m.TotalPoints, m.ExactPredictions, m.CorrectResultPredictions,
                    Position = pos, TotalMembers = lb.Count, PredictionsMade = predCount, m.JoinedAt
                });
            }
            return result;
        }

        public async Task<List<JoinRequest>> GetUserJoinRequestsAsync(int userId)
            => await _db.JoinRequests.Include(jr => jr.Tournament)
                .Where(jr => jr.UserId == userId)
                .OrderByDescending(jr => jr.RequestedAt).ToListAsync();

        private static string GenerateCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var rng = new Random();
            return new string(Enumerable.Range(0, 6).Select(_ => chars[rng.Next(chars.Length)]).ToArray());
        }
    }

    // ─── Prediction Service ───────────────────────────────────────────────────
    public interface IPredictionService
    {
        Task<Prediction> SavePredictionAsync(int userId, int matchId, int tournamentId,
            int homeScore, int awayScore, string? predictedWinner);
        Task<List<Prediction>> GetUserPredictionsAsync(int userId, int tournamentId);
        Task CalculatePredictionsForMatchAsync(int matchId);
        Task<bool> IsPredictionLockedAsync(int matchId, int tournamentId);
    }

    public class PredictionService : IPredictionService
    {
        private readonly AppDbContext _db;
        public PredictionService(AppDbContext db) { _db = db; }

        public async Task<bool> IsPredictionLockedAsync(int matchId, int tournamentId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null || match.Status is "FINISHED" or "LIVE" or "SUSPENDED") return true;
            var tournament = await _db.Tournaments.FindAsync(tournamentId);
            if (tournament == null) return true;
            return DateTime.UtcNow >= match.ScheduledAt.AddMinutes(-tournament.PredictionLockMinutes);
        }

        public async Task<Prediction> SavePredictionAsync(int userId, int matchId, int tournamentId,
            int homeScore, int awayScore, string? predictedWinner)
        {
            if (await IsPredictionLockedAsync(matchId, tournamentId))
                throw new Exception("Las predicciones están cerradas para este partido");

            var existing = await _db.Predictions.FirstOrDefaultAsync(
                p => p.UserId == userId && p.MatchId == matchId && p.TournamentId == tournamentId);

            if (existing != null)
            {
                existing.PredictedHomeScore = homeScore;
                existing.PredictedAwayScore = awayScore;
                existing.PredictedWinner = predictedWinner;
                existing.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                return existing;
            }

            var pred = new Prediction
            {
                UserId = userId, MatchId = matchId, TournamentId = tournamentId,
                PredictedHomeScore = homeScore, PredictedAwayScore = awayScore,
                PredictedWinner = predictedWinner
            };
            _db.Predictions.Add(pred);
            await _db.SaveChangesAsync();
            return pred;
        }

        public async Task<List<Prediction>> GetUserPredictionsAsync(int userId, int tournamentId)
            => await _db.Predictions
                .Include(p => p.Match).ThenInclude(m => m!.HomeTeam)
                .Include(p => p.Match).ThenInclude(m => m!.AwayTeam)
                .Where(p => p.UserId == userId && p.TournamentId == tournamentId)
                .ToListAsync();

        public async Task CalculatePredictionsForMatchAsync(int matchId)
        {
            var match = await _db.Matches.FindAsync(matchId);
            if (match == null || match.Status != "FINISHED") return;

            var predictions = await _db.Predictions
                .Where(p => p.MatchId == matchId && !p.IsCalculated).ToListAsync();

            foreach (var pred in predictions)
            {
                var t = await _db.Tournaments.FindAsync(pred.TournamentId);
                if (t == null) continue;

                int points = 0;
                bool isGroup = match.Stage == "GROUP";

                if (isGroup)
                {
                    bool exact = pred.PredictedHomeScore == match.HomeScore
                              && pred.PredictedAwayScore == match.AwayScore;
                    if (exact && t.EnableExactScore)
                        points = t.PointsExactScore;
                    else if (!exact && t.EnableCorrectResult)
                    {
                        var pr = Math.Sign(pred.PredictedHomeScore - pred.PredictedAwayScore);
                        var rr = Math.Sign((match.HomeScore ?? 0) - (match.AwayScore ?? 0));
                        if (pr == rr) points = t.PointsCorrectResult;
                    }
                }
                else // KO
                {
                    // Exact score bonus
                    bool exact = pred.PredictedHomeScore == match.HomeScore
                              && pred.PredictedAwayScore == match.AwayScore;
                    if (exact && t.EnableExactScore)
                        points += t.PointsExactScore;

                    // Correct KO winner
                    if (t.EnableKOWinner)
                    {
                        bool correctWinner = pred.PredictedWinner == match.Winner
                            || (pred.PredictedHomeScore > pred.PredictedAwayScore && match.Winner == "HOME")
                            || (pred.PredictedAwayScore > pred.PredictedHomeScore && match.Winner == "AWAY")
                            || (pred.PredictedHomeScore == pred.PredictedAwayScore
                                && pred.PredictedWinner == match.Winner);
                        if (correctWinner) points += t.PointsCorrectWinnerKO;
                    }
                }

                pred.PointsEarned = points;
                pred.IsCalculated = true;

                var member = await _db.TournamentMembers
                    .FirstOrDefaultAsync(tm => tm.TournamentId == pred.TournamentId && tm.UserId == pred.UserId);
                if (member != null)
                {
                    member.TotalPoints += points;
                    bool exact = pred.PredictedHomeScore == match.HomeScore && pred.PredictedAwayScore == match.AwayScore;
                    if (exact) member.ExactPredictions++;
                    else if (points > 0) member.CorrectResultPredictions++;
                }
            }
            await _db.SaveChangesAsync();
        }
    }

    // ─── Admin / SuperUser Service ────────────────────────────────────────────
    public interface IAdminService
    {
        Task<List<object>> GetAllUsersAsync();
        Task<List<object>> GetAllTournamentsAsync();
        Task<List<object>> GetUserPredictionsDetailAsync(int userId);
        Task<bool> SetSuperUserAsync(int targetUserId, bool value, int requestingUserId);
        Task<List<object>> GetAllMatchesAsync();
    }

    public class AdminService : IAdminService
    {
        private readonly AppDbContext _db;
        public AdminService(AppDbContext db) { _db = db; }

        public async Task<List<object>> GetAllUsersAsync()
        {
            var users = await _db.Users.Include(u => u.TournamentMemberships)
                .OrderByDescending(u => u.CreatedAt).ToListAsync();
            return users.Select(u => (object)new
            {
                u.Id, u.Username, u.Email, u.IsSuperUser,
                u.EmailNotifications, u.EmailMatchDaySummary, u.CreatedAt, u.LastLoginAt,
                TournamentCount = u.TournamentMemberships.Count
            }).ToList();
        }

        public async Task<List<object>> GetAllTournamentsAsync()
        {
            var ts = await _db.Tournaments.Include(t => t.Owner).Include(t => t.Members)
                .OrderByDescending(t => t.CreatedAt).ToListAsync();
            return ts.Select(t => (object)new
            {
                t.Id, t.Name, t.Code, t.IsPublic, t.RequiresApproval, t.CreatedAt,
                t.PredictionLockMinutes, t.PointsExactScore, t.PointsCorrectResult, t.PointsCorrectWinnerKO,
                t.EnableExactScore, t.EnableCorrectResult, t.EnableKOWinner,
                Owner = new { t.Owner!.Id, t.Owner.Username, t.Owner.Email },
                MemberCount = t.Members.Count
            }).ToList();
        }

        public async Task<List<object>> GetAllMatchesAsync()
        {
            var ms = await _db.Matches.Include(m => m.HomeTeam).Include(m => m.AwayTeam)
                .OrderBy(m => m.ScheduledAt).ToListAsync();
            return ms.Select(m => (object)new
            {
                m.Id, m.MatchNumber, m.Stage, m.Group, m.Status,
                m.HomeScore, m.AwayScore, m.Winner, m.ScheduledAt,
                m.OriginalScheduledAt, m.SuspensionReason,
                HomeTeam = m.HomeTeam == null ? null : new { m.HomeTeam.Id, m.HomeTeam.Name, m.HomeTeam.Code, m.HomeTeam.FlagEmoji, m.HomeTeam.LogoUrl },
                AwayTeam = m.AwayTeam == null ? null : new { m.AwayTeam.Id, m.AwayTeam.Name, m.AwayTeam.Code, m.AwayTeam.FlagEmoji, m.AwayTeam.LogoUrl }
            }).ToList();
        }

        public async Task<List<object>> GetUserPredictionsDetailAsync(int userId)
        {
            var preds = await _db.Predictions
                .Include(p => p.Match).ThenInclude(m => m!.HomeTeam)
                .Include(p => p.Match).ThenInclude(m => m!.AwayTeam)
                .Include(p => p.Tournament).Include(p => p.User)
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAt).ToListAsync();
            return preds.Select(p => (object)new
            {
                p.Id, p.TournamentId, TournamentName = p.Tournament?.Name,
                Match = new
                {
                    p.Match!.Id, p.Match.Stage, p.Match.Group,
                    Home = p.Match.HomeTeam?.Name, Away = p.Match.AwayTeam?.Name,
                    p.Match.Status, p.Match.HomeScore, p.Match.AwayScore
                },
                p.PredictedHomeScore, p.PredictedAwayScore, p.PredictedWinner,
                p.PointsEarned, p.IsCalculated, p.CreatedAt, p.UpdatedAt
            }).ToList();
        }

        public async Task<bool> SetSuperUserAsync(int targetUserId, bool value, int requestingUserId)
        {
            var requester = await _db.Users.FindAsync(requestingUserId);
            if (requester == null || !requester.IsSuperUser) return false;
            var target = await _db.Users.FindAsync(targetUserId);
            if (target == null) return false;
            target.IsSuperUser = value;
            await _db.SaveChangesAsync();
            return true;
        }
    }

    // ─── Features (runtime toggles) ───────────────────────────────────────────
    public interface IFeaturesService
    {
        bool SimulateEnabled { get; }
        void SetSimulateEnabled(bool enabled);
    }

    public class FeaturesService : IFeaturesService
    {
        private bool _simulateEnabled;
        public FeaturesService(IConfiguration config)
        {
            _simulateEnabled = config.GetValue<bool>("Features:SimulateEnabled", true);
        }
        public bool SimulateEnabled => _simulateEnabled;
        public void SetSimulateEnabled(bool enabled) { _simulateEnabled = enabled; }
    }
}
