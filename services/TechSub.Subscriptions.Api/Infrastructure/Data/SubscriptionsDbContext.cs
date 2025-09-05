using Microsoft.EntityFrameworkCore;
using TechSub.Subscriptions.Api.Domain.Entities;

namespace TechSub.Subscriptions.Api.Infrastructure.Data;

public class SubscriptionsDbContext : DbContext
{
    public SubscriptionsDbContext(DbContextOptions<SubscriptionsDbContext> options) : base(options) { }

    public DbSet<Plan> Plans { get; set; } = null!;
    public DbSet<Subscription> Subscriptions { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Plan Configuration
        modelBuilder.Entity<Plan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.MonthlyPrice).HasColumnType("decimal(18,2)");
            entity.Property(e => e.AnnualPrice).HasColumnType("decimal(18,2)");
            entity.HasIndex(e => e.Name).IsUnique();
            
            // Static seed data with fixed GUIDs
            entity.HasData(
                new {
                    Id = new Guid("550e8400-e29b-41d4-a716-446655440001"),
                    Name = "Free",
                    Description = "Plano gratuito com recursos básicos",
                    MonthlyPrice = 0m,
                    AnnualPrice = 0m,
                    IsTrialEligible = false,
                    TrialDays = 0,
                    IsActive = true,
                    CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    UpdatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new {
                    Id = new Guid("550e8400-e29b-41d4-a716-446655440002"),
                    Name = "Basic",
                    Description = "Plano básico com recursos essenciais",
                    MonthlyPrice = 29.90m,
                    AnnualPrice = 299m,
                    IsTrialEligible = true,
                    TrialDays = 7,
                    IsActive = true,
                    CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    UpdatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new {
                    Id = new Guid("550e8400-e29b-41d4-a716-446655440000"),
                    Name = "Pro",
                    Description = "Plano profissional com recursos completos",
                    MonthlyPrice = 49.90m,
                    AnnualPrice = 499m,
                    IsTrialEligible = true,
                    TrialDays = 7,
                    IsActive = true,
                    CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    UpdatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );
        });

        // Subscription Configuration
        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CurrentPrice).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Status).HasConversion<string>();
            entity.Property(e => e.BillingCycle).HasConversion<string>();
            
            // User can have only one active subscription at a time
            entity.HasIndex(e => e.UserId);
            
            // Relationship with Plan
            entity.HasOne(e => e.Plan)
                  .WithMany()
                  .HasForeignKey(e => e.PlanId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
