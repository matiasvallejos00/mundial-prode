using System.ComponentModel.DataAnnotations;

namespace MundialProde.Models
{
    public class User
    {
        public int Id { get; set; }
        [Required] public string Username { get; set; } = "";
        [Required] public string Email { get; set; } = "";
        [Required] public string PasswordHash { get; set; } = "";
        public string AvatarUrl { get; set; } = "";
        public bool IsSuperUser { get; set; } = false;
        public bool EmailNotifications { get; set; } = true;
        public bool EmailMatchDaySummary { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
        public ICollection<TournamentMember> TournamentMemberships { get; set; } = new List<TournamentMember>();
        public ICollection<Prediction> Predictions { get; set; } = new List<Prediction>();
    }

    public class Team
    {
        public int Id { get; set; }
        [Required] public string Name { get; set; } = "";
        [Required] public string Code { get; set; } = "";
        public string FlagEmoji { get; set; } = "";
        public string Group { get; set; } = "";
        public int? ApiFootballId { get; set; }    // ID from api-football
        public string? LogoUrl { get; set; }        // team logo from api-football
    }

    public class Match
    {
        public int Id { get; set; }
        public int? HomeTeamId { get; set; }
        public int? AwayTeamId { get; set; }
        public Team? HomeTeam { get; set; }
        public Team? AwayTeam { get; set; }
        public string Stage { get; set; } = "";
        public string Group { get; set; } = "";
        public int MatchNumber { get; set; }
        public DateTime ScheduledAt { get; set; }
        public DateTime? OriginalScheduledAt { get; set; }
        public string? SuspensionReason { get; set; }
        public int? HomeScore { get; set; }
        public int? AwayScore { get; set; }
        public string? Winner { get; set; }
        public string Status { get; set; } = "SCHEDULED";
        public bool NotificationSent { get; set; } = false;
        public DateTime? MatchDayDate { get; set; }

        // API-Football integration
        public int? ApiFootballFixtureId { get; set; }  // fixture ID from api-football
        public string? Venue { get; set; }               // stadium name
        public string? City { get; set; }                // city
        public string? RefereeInfo { get; set; }         // referee name
        public DateTime? LastSyncedAt { get; set; }      // last time synced from API
        public string? ApiRawStatus { get; set; }        // raw status string from API (FT, NS, 1H, etc.)
    }

    public class Tournament
    {
        public int Id { get; set; }
        [Required] public string Name { get; set; } = "";
        [Required] public string Code { get; set; } = "";
        public int OwnerId { get; set; }
        public User? Owner { get; set; }
        public bool IsPublic { get; set; } = false;
        public bool RequiresApproval { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Description { get; set; } = "";
        public ICollection<TournamentMember> Members { get; set; } = new List<TournamentMember>();
        public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();
        public int PointsExactScore { get; set; } = 3;
        public int PointsCorrectResult { get; set; } = 1;
        public int PointsCorrectWinnerKO { get; set; } = 2;
        public int PredictionLockMinutes { get; set; } = 60;
        public bool EnableExactScore { get; set; } = true;
        public bool EnableCorrectResult { get; set; } = true;
        public bool EnableKOWinner { get; set; } = true;
    }

    public class TournamentMember
    {
        public int Id { get; set; }
        public int TournamentId { get; set; }
        public Tournament? Tournament { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public int TotalPoints { get; set; } = 0;
        public int ExactPredictions { get; set; } = 0;
        public int CorrectResultPredictions { get; set; } = 0;
        public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    }

    public class JoinRequest
    {
        public int Id { get; set; }
        public int TournamentId { get; set; }
        public Tournament? Tournament { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public string Status { get; set; } = "PENDING";
        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewNote { get; set; }
    }

    public class Prediction
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public int MatchId { get; set; }
        public Match? Match { get; set; }
        public int TournamentId { get; set; }
        public Tournament? Tournament { get; set; }
        public int PredictedHomeScore { get; set; }
        public int PredictedAwayScore { get; set; }
        public string? PredictedWinner { get; set; }
        public int PointsEarned { get; set; } = 0;
        public bool IsCalculated { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }

    public class NotificationLog
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int MatchId { get; set; }
        public string Type { get; set; } = "";
        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }

    public class MatchDaySummaryLog
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int TournamentId { get; set; }
        public string MatchDayKey { get; set; } = "";
        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Tracks every API-Football request to enforce the 100/day limit.
    /// One row per HTTP call made, keyed by UTC date.
    /// </summary>
    public class ApiRequestLog
    {
        public int Id { get; set; }
        public string DateKey { get; set; } = "";    // "2026-06-12"
        public string Endpoint { get; set; } = "";   // e.g. "/fixtures"
        public string? Parameters { get; set; }      // query params for audit
        public DateTime CalledAt { get; set; } = DateTime.UtcNow;
        public int ResponseStatus { get; set; }      // HTTP status
        public string? ErrorMessage { get; set; }
        public int RemainingFromHeader { get; set; } = -1; // x-ratelimit-requests-remaining
    }
}
