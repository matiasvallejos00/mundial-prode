using Microsoft.EntityFrameworkCore;
using MundialProde.Data;
using MundialProde.Models;

namespace MundialProde.Services
{
    public class NotificationBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NotificationBackgroundService> _logger;
        private readonly TimeSpan _interval = TimeSpan.FromMinutes(5);

        public NotificationBackgroundService(IServiceScopeFactory sf, ILogger<NotificationBackgroundService> l)
        { _scopeFactory = sf; _logger = l; }

        protected override async Task ExecuteAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await ProcessRemindersAsync();
                    await ProcessMatchDaySummariesAsync();
                }
                catch (Exception ex) { _logger.LogError(ex, "Notification background error"); }
                await Task.Delay(_interval, ct);
            }
        }

        // ── Pre-match reminders ──────────────────────────────────────────────
        private async Task ProcessRemindersAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var emailSvc = scope.ServiceProvider.GetRequiredService<IEmailService>();
            var now = DateTime.UtcNow;

            var upcoming = await db.Matches
                .Include(m => m.HomeTeam).Include(m => m.AwayTeam)
                .Where(m => m.Status == "SCHEDULED"
                    && !m.NotificationSent
                    && m.HomeTeamId != null
                    && m.ScheduledAt > now.AddMinutes(30)
                    && m.ScheduledAt <= now.AddMinutes(120))
                .ToListAsync();

            foreach (var match in upcoming)
            {
                var matchInfo = $"{match.HomeTeam?.FlagEmoji} {match.HomeTeam?.Name} vs {match.AwayTeam?.Name} {match.AwayTeam?.FlagEmoji}";

                var usersInTournaments = await db.TournamentMembers
                    .Include(tm => tm.User)
                    .Where(tm => tm.User!.EmailNotifications)
                    .Select(tm => tm.User!)
                    .Distinct()
                    .ToListAsync();

                foreach (var user in usersInTournaments)
                {
                    var alreadyNotified = await db.NotificationLogs
                        .AnyAsync(nl => nl.UserId == user.Id && nl.MatchId == match.Id && nl.Type == "REMINDER");
                    if (alreadyNotified) continue;

                    var userTourneyIds = await db.TournamentMembers
                        .Where(tm => tm.UserId == user.Id)
                        .Select(tm => tm.TournamentId).ToListAsync();

                    var hasPred = await db.Predictions.AnyAsync(p =>
                        p.UserId == user.Id && p.MatchId == match.Id && userTourneyIds.Contains(p.TournamentId));

                    if (!hasPred)
                    {
                        await emailSvc.SendReminderAsync(user.Email, user.Username, matchInfo, match.ScheduledAt);
                        try
                        {
                            db.NotificationLogs.Add(new NotificationLog { UserId = user.Id, MatchId = match.Id, Type = "REMINDER" });
                            await db.SaveChangesAsync();
                        }
                        catch { }
                    }
                }
                match.NotificationSent = true;
            }
            await db.SaveChangesAsync();
        }

        // ── Post-date summaries ──────────────────────────────────────────────
        // Runs after all matches of a day are finished; sends once per user per tournament per day
        private async Task ProcessMatchDaySummariesAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var emailSvc = scope.ServiceProvider.GetRequiredService<IEmailService>();
            var now = DateTime.UtcNow;

            // Find days that have finished matches whose summary hasn't been sent yet
            // We look at days in the past (at least 2 hours ago to ensure all results are in)
            var finishedDays = await db.Matches
                .Where(m => m.Status == "FINISHED"
                    && m.MatchDayDate != null
                    && m.MatchDayDate < now.AddHours(-2).Date)
                .Select(m => m.MatchDayDate!.Value.Date)
                .Distinct()
                .ToListAsync();

            foreach (var day in finishedDays)
            {
                var dayKey = day.ToString("yyyy-MM-dd");

                // All finished matches of that day
                var dayMatches = await db.Matches
                    .Include(m => m.HomeTeam).Include(m => m.AwayTeam)
                    .Where(m => m.Status == "FINISHED" && m.MatchDayDate!.Value.Date == day)
                    .ToListAsync();

                // All tournaments that had predictions on those matches
                var matchIds = dayMatches.Select(m => m.Id).ToList();

                var tournamentIds = await db.Predictions
                    .Where(p => matchIds.Contains(p.MatchId) && p.IsCalculated)
                    .Select(p => p.TournamentId)
                    .Distinct()
                    .ToListAsync();

                foreach (var tournamentId in tournamentIds)
                {
                    var tournament = await db.Tournaments.FindAsync(tournamentId);
                    if (tournament == null) continue;

                    // All members of this tournament
                    var members = await db.TournamentMembers
                        .Include(tm => tm.User)
                        .Where(tm => tm.TournamentId == tournamentId && tm.User!.EmailMatchDaySummary)
                        .ToListAsync();

                    // Leaderboard
                    var fullLb = await db.TournamentMembers
                        .Include(tm => tm.User)
                        .Where(tm => tm.TournamentId == tournamentId)
                        .OrderByDescending(tm => tm.TotalPoints)
                        .ToListAsync();

                    foreach (var member in members)
                    {
                        // Already sent?
                        var alreadySent = await db.MatchDaySummaryLogs.AnyAsync(l =>
                            l.UserId == member.UserId && l.TournamentId == tournamentId && l.MatchDayKey == dayKey);
                        if (alreadySent) continue;

                        // Build match summary items
                        var summaryItems = dayMatches.Select(m => {
                            var pred = db.Predictions.FirstOrDefault(p =>
                                p.UserId == member.UserId && p.MatchId == m.Id && p.TournamentId == tournamentId);
                            return new MatchSummaryItem(
                                HomeTeam: m.HomeTeam?.Name ?? "?",
                                HomeFlag: m.HomeTeam?.FlagEmoji ?? "",
                                AwayTeam: m.AwayTeam?.Name ?? "?",
                                AwayFlag: m.AwayTeam?.FlagEmoji ?? "",
                                HomeScore: m.HomeScore ?? 0,
                                AwayScore: m.AwayScore ?? 0,
                                PredHomeScore: pred?.PredictedHomeScore,
                                PredAwayScore: pred?.PredictedAwayScore,
                                PredAdvancement: pred?.PredictedWinner,
                                PointsEarned: pred?.PointsEarned ?? 0,
                                HadPrediction: pred != null,
                                Stage: m.Stage
                            );
                        }).ToList();

                        var pointsToday = summaryItems.Sum(i => i.PointsEarned);
                        var position = fullLb.FindIndex(x => x.UserId == member.UserId) + 1;
                        var leaderboard = fullLb.Select((x, i) => new LeaderboardEntry(
                            i + 1, x.User?.Username ?? "?", x.TotalPoints, x.UserId == member.UserId
                        )).ToList();

                        await emailSvc.SendMatchDaySummaryAsync(
                            member.User!.Email, member.User.Username,
                            tournament.Name, tournamentId,
                            summaryItems, pointsToday, member.TotalPoints,
                            position, fullLb.Count, leaderboard);

                        try
                        {
                            db.MatchDaySummaryLogs.Add(new MatchDaySummaryLog
                            {
                                UserId = member.UserId,
                                TournamentId = tournamentId,
                                MatchDayKey = dayKey
                            });
                            await db.SaveChangesAsync();
                        }
                        catch { }
                    }
                }
            }
        }
    }
}
