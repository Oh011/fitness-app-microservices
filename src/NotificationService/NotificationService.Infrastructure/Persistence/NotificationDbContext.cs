using Microsoft.EntityFrameworkCore;
using NotificationService.Domain.Entities;
using Shared.Infrastructure.Messaging;

namespace NotificationService.Infrastructure.Persistence;

public sealed class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options) { }

    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Notification>(b =>
        {
            b.ToTable("Notifications");
            b.HasKey(x => x.Id);
            b.Property(x => x.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.Title).HasMaxLength(160).IsRequired();
            b.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            b.Property(x => x.ReferenceCode).HasMaxLength(100);
            b.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAtUtc });
        });

        modelBuilder.ApplyMassTransitOutboxConfiguration();
    }
}
