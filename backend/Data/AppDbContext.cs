using Microsoft.EntityFrameworkCore;
using MundialProde.Models;

namespace MundialProde.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Team> Teams { get; set; }
        public DbSet<Match> Matches { get; set; }
        public DbSet<Tournament> Tournaments { get; set; }
        public DbSet<TournamentMember> TournamentMembers { get; set; }
        public DbSet<JoinRequest> JoinRequests { get; set; }
        public DbSet<Prediction> Predictions { get; set; }
        public DbSet<NotificationLog> NotificationLogs { get; set; }
        public DbSet<MatchDaySummaryLog> MatchDaySummaryLogs { get; set; }
        public DbSet<ApiRequestLog> ApiRequestLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<Tournament>().HasIndex(t => t.Code).IsUnique();
            modelBuilder.Entity<TournamentMember>()
                .HasIndex(tm => new { tm.TournamentId, tm.UserId }).IsUnique();
            modelBuilder.Entity<JoinRequest>()
                .HasIndex(jr => new { jr.TournamentId, jr.UserId }).IsUnique();
            modelBuilder.Entity<Prediction>()
                .HasIndex(p => new { p.UserId, p.MatchId, p.TournamentId }).IsUnique();
            modelBuilder.Entity<NotificationLog>()
                .HasIndex(n => new { n.UserId, n.MatchId, n.Type }).IsUnique();
            modelBuilder.Entity<MatchDaySummaryLog>()
                .HasIndex(m => new { m.UserId, m.TournamentId, m.MatchDayKey }).IsUnique();
            modelBuilder.Entity<Match>()
                .HasIndex(m => m.ApiFootballFixtureId);
            modelBuilder.Entity<Team>()
                .HasIndex(t => t.ApiFootballId);
            modelBuilder.Entity<ApiRequestLog>()
                .HasIndex(a => a.DateKey);

            modelBuilder.Entity<Match>()
                .HasOne(m => m.HomeTeam).WithMany()
                .HasForeignKey(m => m.HomeTeamId).OnDelete(DeleteBehavior.SetNull);
            modelBuilder.Entity<Match>()
                .HasOne(m => m.AwayTeam).WithMany()
                .HasForeignKey(m => m.AwayTeamId).OnDelete(DeleteBehavior.SetNull);
            modelBuilder.Entity<JoinRequest>()
                .HasOne(jr => jr.Tournament).WithMany(t => t.JoinRequests)
                .HasForeignKey(jr => jr.TournamentId).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<JoinRequest>()
                .HasOne(jr => jr.User).WithMany()
                .HasForeignKey(jr => jr.UserId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
