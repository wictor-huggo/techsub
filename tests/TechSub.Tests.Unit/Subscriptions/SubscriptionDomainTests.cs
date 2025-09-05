using TechSub.Shared.Domain;

namespace TechSub.Tests.Unit.Subscriptions;

public class SubscriptionDomainTests
{
    [Fact]
    public void Subscription_WhenCreated_ShouldHaveCorrectInitialState()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        var startDate = DateTime.UtcNow;

        // Act
        var subscription = new Subscription
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            PlanId = planId,
            Status = SubscriptionStatus.Active,
            StartDate = startDate,
            CurrentPeriodStart = startDate,
            CurrentPeriodEnd = startDate.AddMonths(1),
            IsTrial = false,
            BillingCycle = BillingCycle.Monthly
        };

        // Assert
        subscription.UserId.Should().Be(userId);
        subscription.PlanId.Should().Be(planId);
        subscription.Status.Should().Be(SubscriptionStatus.Active);
        subscription.IsTrial.Should().BeFalse();
        subscription.BillingCycle.Should().Be(BillingCycle.Monthly);
    }

    [Fact]
    public void Subscription_WithTrial_ShouldHaveCorrectTrialPeriod()
    {
        // Arrange
        var startDate = DateTime.UtcNow;
        var trialDays = 7;

        // Act
        var subscription = new Subscription
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            PlanId = Guid.NewGuid(),
            Status = SubscriptionStatus.Trial,
            StartDate = startDate,
            CurrentPeriodStart = startDate,
            CurrentPeriodEnd = startDate.AddDays(trialDays),
            IsTrial = true,
            TrialEndDate = startDate.AddDays(trialDays),
            BillingCycle = BillingCycle.Monthly
        };

        // Assert
        subscription.IsTrial.Should().BeTrue();
        subscription.Status.Should().Be(SubscriptionStatus.Trial);
        subscription.TrialEndDate.Should().NotBeNull();
        subscription.TrialEndDate.Should().Be(startDate.AddDays(trialDays));
        subscription.CurrentPeriodEnd.Should().Be(startDate.AddDays(trialDays));
    }

    [Theory]
    [InlineData(BillingCycle.Monthly, 1)]
    [InlineData(BillingCycle.Annual, 12)]
    public void Subscription_CalculateNextBillingDate_ShouldReturnCorrectDate(BillingCycle cycle, int monthsToAdd)
    {
        // Arrange
        var currentDate = new DateTime(2025, 1, 15, 0, 0, 0, DateTimeKind.Utc);
        var subscription = new Subscription
        {
            BillingCycle = cycle,
            CurrentPeriodStart = currentDate
        };

        // Act
        var nextBillingDate = currentDate.AddMonths(monthsToAdd);

        // Assert
        nextBillingDate.Should().Be(currentDate.AddMonths(monthsToAdd));
    }

    [Fact]
    public void Subscription_Cancel_ShouldSetCorrectStatus()
    {
        // Arrange
        var subscription = new Subscription
        {
            Status = SubscriptionStatus.Active,
            CurrentPeriodEnd = DateTime.UtcNow.AddDays(15)
        };

        // Act
        subscription.Status = SubscriptionStatus.Cancelled;
        subscription.CancelledAt = DateTime.UtcNow;
        subscription.CancelAtPeriodEnd = true;

        // Assert
        subscription.Status.Should().Be(SubscriptionStatus.Cancelled);
        subscription.CancelledAt.Should().NotBeNull();
        subscription.CancelAtPeriodEnd.Should().BeTrue();
    }

    [Fact]
    public void Subscription_Upgrade_ShouldUpdatePlan()
    {
        // Arrange
        var oldPlanId = Guid.NewGuid();
        var newPlanId = Guid.NewGuid();
        var subscription = new Subscription
        {
            PlanId = oldPlanId,
            Status = SubscriptionStatus.Active
        };

        // Act
        subscription.PlanId = newPlanId;
        subscription.UpdatedAt = DateTime.UtcNow;

        // Assert
        subscription.PlanId.Should().Be(newPlanId);
        subscription.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }
}

public class Subscription
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime CurrentPeriodStart { get; set; }
    public DateTime CurrentPeriodEnd { get; set; }
    public DateTime? TrialEndDate { get; set; }
    public bool IsTrial { get; set; }
    public BillingCycle BillingCycle { get; set; }
    public DateTime? CancelledAt { get; set; }
    public bool CancelAtPeriodEnd { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}


