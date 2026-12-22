using Microsoft.EntityFrameworkCore;
using ProgressTrackingService.Domain.Entities;
using Shared.Infrastructure.Messaging;

namespace ProgressTrackingService.Infrastructure.Persistence;

public sealed class ProgressTrackingDbContext : DbContext
{
    public ProgressTrackingDbContext(DbContextOptions<ProgressTrackingDbContext> options) : base(options) { }

    public DbSet<WorkoutLog> WorkoutLogs => Set<WorkoutLog>();
    public DbSet<WeightEntry> WeightEntries => Set<WeightEntry>();
    public DbSet<UserProgressStats> UserProgressStats => Set<UserProgressStats>();
    public DbSet<UserAchievement> UserAchievements => Set<UserAchievement>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<WorkoutLog>(b =>
        {
            b.ToTable("WorkoutLogs");
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.UserId, x.CompletedAtUtc });
        });

        modelBuilder.Entity<WeightEntry>(b =>
        {
            b.ToTable("WeightEntries");
            b.HasKey(x => x.Id);
            b.Property(x => x.Notes).HasMaxLength(300);
            b.HasIndex(x => new { x.UserId, x.RecordedAtUtc });
        });

        modelBuilder.Entity<UserProgressStats>(b =>
        {
            b.ToTable("UserProgressStats");
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
        });

        modelBuilder.Entity<UserAchievement>(b =>
        {
            b.ToTable("UserAchievements");
            b.HasKey(x => x.Id);
            b.Property(x => x.AchievementCode).HasMaxLength(64).IsRequired();
            b.Property(x => x.Title).HasMaxLength(120).IsRequired();
            b.Property(x => x.Description).HasMaxLength(400).IsRequired();
            b.HasIndex(x => new { x.UserId, x.AchievementCode }).IsUnique();
        });

        modelBuilder.ApplyMassTransitOutboxConfiguration();
    }
}
