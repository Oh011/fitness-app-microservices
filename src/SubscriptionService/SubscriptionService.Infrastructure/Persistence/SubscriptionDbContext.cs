using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Messaging;
using SubscriptionService.Domain.Entities;

namespace SubscriptionService.Infrastructure.Persistence;

public sealed class SubscriptionDbContext : DbContext
{
    public SubscriptionDbContext(DbContextOptions<SubscriptionDbContext> options) : base(options) { }

    public DbSet<UserSubscription> Subscriptions => Set<UserSubscription>();
    public DbSet<SubscriptionHistory> SubscriptionHistories => Set<SubscriptionHistory>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserSubscription>(b =>
        {
            b.ToTable("Subscriptions");
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.Tier).HasMaxLength(32).IsRequired();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        });

        modelBuilder.Entity<SubscriptionHistory>(b =>
        {
            b.ToTable("SubscriptionHistories");
            b.HasKey(x => x.Id);
            b.Property(x => x.FromTier).HasMaxLength(32).IsRequired();
            b.Property(x => x.ToTier).HasMaxLength(32).IsRequired();
            b.Property(x => x.Action).HasMaxLength(32).IsRequired();
            b.Property(x => x.Reason).HasMaxLength(300);
            b.HasIndex(x => new { x.UserId, x.OccurredAtUtc });
        });

        modelBuilder.ApplyMassTransitOutboxConfiguration();
    }
}
