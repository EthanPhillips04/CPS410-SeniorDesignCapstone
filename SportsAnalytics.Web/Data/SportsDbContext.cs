
using Microsoft.EntityFrameworkCore;
using SportsAnalytics.Web.Models;

namespace SportsAnalytics.Web.Data;

public class SportsDbContext : DbContext
{
    public SportsDbContext(
        DbContextOptions<SportsDbContext> options)
        : base(options)
    {
    }

    // Existing statistics table
    public DbSet<BasketballPlayer> BasketballPlayers
        => Set<BasketballPlayer>();

    // New player & team tables & stats table for NBA data
    public DbSet<NbaPlayer> NbaPlayers
        => Set<NbaPlayer>();

    public DbSet<NbaTeam> NbaTeams
        => Set<NbaTeam>();

    public DbSet<NbaGame> NbaGames
        => Set<NbaGame>();

    public DbSet<NbaPlayerGameStat> NbaPlayerGameStats
        => Set<NbaPlayerGameStat>();

    // Application accounts and their saved lineups.
    public DbSet<AppUser> Users => Set<AppUser>();

    public DbSet<SavedTeam> SavedTeams => Set<SavedTeam>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        // Enforce unique sign-in names and link saved lineups to their owners.
        modelBuilder.Entity<AppUser>(user =>
        {
            user.Property(account => account.UserName).HasMaxLength(40);
            user.Property(account => account.NormalizedUserName).HasMaxLength(40);
            user.HasIndex(account => account.NormalizedUserName).IsUnique();
        });

        modelBuilder.Entity<SavedTeam>(team =>
        {
            team.Property(lineup => lineup.Name).HasMaxLength(80);
            team.Property(lineup => lineup.Slots)
                .HasConversion(
                    slots => System.Text.Json.JsonSerializer.Serialize(slots, (System.Text.Json.JsonSerializerOptions?)null),
                    json => System.Text.Json.JsonSerializer.Deserialize<SavedTeamSlot[]>(json, (System.Text.Json.JsonSerializerOptions?)null)!)
                .HasColumnType("jsonb")
                .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<SavedTeamSlot[]>(
                    (left, right) => left == right || (left != null && right != null && left.SequenceEqual(right)),
                    slots => slots.Aggregate(0, (hash, slot) => HashCode.Combine(hash, slot)),
                    slots => slots.ToArray()));
            team.HasOne<AppUser>().WithMany().HasForeignKey(lineup => lineup.UserId);
            team.HasIndex(lineup => new { lineup.UserId, lineup.SavedAt });
        });

        modelBuilder.Entity<BasketballPlayer>()
            .HasIndex(p => new
            {
                p.NbaPlayerId,
                p.Season
            })
            .IsUnique();

        modelBuilder.Entity<NbaPlayer>()
            .HasIndex(p => p.BallDontLiePlayerId)
            .IsUnique();

        modelBuilder.Entity<NbaTeam>()
            .HasIndex(t => t.BallDontLieTeamId)
            .IsUnique();

        modelBuilder.Entity<NbaPlayer>()
            .HasOne(p => p.Team)
            .WithMany(t => t.Players)
            .HasForeignKey(p => p.NbaTeamId);

        // Each BALLDONTLIE game ID must be unique.
        modelBuilder.Entity<NbaGame>()
            .HasIndex(g => g.BallDontLieGameId)
            .IsUnique();

        // A player can have only one stat row per game.
        modelBuilder.Entity<NbaPlayerGameStat>()
            .HasIndex(s => new
            {
                s.NbaPlayerId,
                s.NbaGameId
            })
            .IsUnique();

        // Connect each stat to its player.
        modelBuilder.Entity<NbaPlayerGameStat>()
            .HasOne(s => s.Player)
            .WithMany()
            .HasForeignKey(s => s.NbaPlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Connect each stat to its game.
        modelBuilder.Entity<NbaPlayerGameStat>()
            .HasOne(s => s.Game)
            .WithMany()
            .HasForeignKey(s => s.NbaGameId)
            .OnDelete(DeleteBehavior.Restrict);

    }
}

