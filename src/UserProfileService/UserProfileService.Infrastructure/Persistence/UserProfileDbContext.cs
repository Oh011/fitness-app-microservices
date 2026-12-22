using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Messaging;
using UserProfileService.Domain.Entities;

namespace UserProfileService.Infrastructure.Persistence;

public sealed class UserProfileDbContext : DbContext
{
    public UserProfileDbContext(DbContextOptions<UserProfileDbContext> options) : base(options) { }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserProfile>(b =>
        {
            b.ToTable("UserProfiles");
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.Email).HasMaxLength(256).IsRequired();
            b.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
            b.Property(x => x.Bio).HasMaxLength(500);
            b.Property(x => x.Gender).HasMaxLength(32);
            b.Property(x => x.AvatarUrl).HasMaxLength(512);
            b.Property(x => x.SubscriptionTierCached).HasMaxLength(32).IsRequired();

            b.HasOne(x => x.Settings)
                .WithOne(s => s.Profile)
                .HasForeignKey<UserSettings>(s => s.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UserSettings>(b =>
        {
            b.ToTable("UserSettings");
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.PreferredUnitSystem).HasMaxLength(20).IsRequired();
            b.Property(x => x.Language).HasMaxLength(16).IsRequired();
        });

        modelBuilder.ApplyMassTransitOutboxConfiguration();
    }
}
