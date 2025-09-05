using TechSub.Shared.Domain;

namespace TechSub.Tests.Unit.Billing;

public class MrrCalculationTests
{
    [Fact]
    public void CalculateMRR_WithMonthlySubscriptions_ShouldReturnCorrectTotal()
    {
        // Arrange
        var subscriptions = new List<MrrSubscription>
        {
            new() { PlanPrice = 29.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Active },
            new() { PlanPrice = 49.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Active },
            new() { PlanPrice = 99.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Active }
        };

        // Act
        var mrr = subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Sum(s => s.BillingCycle == BillingCycle.Monthly ? s.PlanPrice : s.PlanPrice / 12);

        // Assert
        mrr.Should().Be(179.70m);
    }

    [Fact]
    public void CalculateMRR_WithAnnualSubscriptions_ShouldDivideBy12()
    {
        // Arrange
        var subscriptions = new List<MrrSubscription>
        {
            new() { PlanPrice = 299.00m, BillingCycle = BillingCycle.Annual, Status = SubscriptionStatus.Active },
            new() { PlanPrice = 499.00m, BillingCycle = BillingCycle.Annual, Status = SubscriptionStatus.Active },
            new() { PlanPrice = 999.00m, BillingCycle = BillingCycle.Annual, Status = SubscriptionStatus.Active }
        };

        // Act
        var mrr = subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Sum(s => s.BillingCycle == BillingCycle.Monthly ? s.PlanPrice : Math.Round(s.PlanPrice / 12, 2));

        // Assert
        var expectedMrr = Math.Round(299.00m / 12, 2) + Math.Round(499.00m / 12, 2) + Math.Round(999.00m / 12, 2);
        mrr.Should().Be(expectedMrr);
    }

    [Fact]
    public void CalculateMRR_WithMixedBillingCycles_ShouldCalculateCorrectly()
    {
        // Arrange
        var subscriptions = new List<MrrSubscription>
        {
            new() { PlanPrice = 29.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Active },
            new() { PlanPrice = 299.00m, BillingCycle = BillingCycle.Annual, Status = SubscriptionStatus.Active },
            new() { PlanPrice = 49.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Active }
        };

        // Act
        var mrr = subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Sum(s => s.BillingCycle == BillingCycle.Monthly ? s.PlanPrice : Math.Round(s.PlanPrice / 12, 2));

        // Assert
        var expectedMrr = 29.90m + Math.Round(299.00m / 12, 2) + 49.90m;
        mrr.Should().Be(expectedMrr);
    }

    [Fact]
    public void CalculateMRR_ShouldExcludeInactiveSubscriptions()
    {
        // Arrange
        var subscriptions = new List<MrrSubscription>
        {
            new() { PlanPrice = 29.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Active },
            new() { PlanPrice = 49.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Cancelled },
            new() { PlanPrice = 99.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Expired }
        };

        // Act
        var mrr = subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Sum(s => s.PlanPrice);

        // Assert
        mrr.Should().Be(29.90m);
    }

    [Fact]
    public void CalculateMRR_WithTrialSubscriptions_ShouldIncludeInMRR()
    {
        // Arrange
        var subscriptions = new List<MrrSubscription>
        {
            new() { PlanPrice = 29.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Trial },
            new() { PlanPrice = 49.90m, BillingCycle = BillingCycle.Monthly, Status = SubscriptionStatus.Active }
        };

        // Act
        var mrrIncludingTrials = subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trial)
            .Sum(s => s.PlanPrice);

        var mrrExcludingTrials = subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active)
            .Sum(s => s.PlanPrice);

        // Assert
        mrrIncludingTrials.Should().Be(79.80m);
        mrrExcludingTrials.Should().Be(49.90m);
    }

    [Fact]
    public void CalculateChurnRate_ShouldReturnCorrectPercentage()
    {
        // Arrange
        var startOfMonthActiveCount = 100;
        var churnedCount = 5;

        // Act
        var churnRate = (decimal)churnedCount / startOfMonthActiveCount * 100;

        // Assert
        churnRate.Should().Be(5.0m);
    }

    [Fact]
    public void CalculateExpansionMRR_ShouldTrackUpgrades()
    {
        // Arrange
        var upgrades = new List<MrrChange>
        {
            new() { OldPrice = 29.90m, NewPrice = 49.90m, Type = MrrChangeType.Upgrade },
            new() { OldPrice = 49.90m, NewPrice = 99.90m, Type = MrrChangeType.Upgrade }
        };

        // Act
        var expansionMrr = upgrades
            .Where(u => u.Type == MrrChangeType.Upgrade)
            .Sum(u => u.NewPrice - u.OldPrice);

        // Assert
        expansionMrr.Should().Be(70.00m);
    }

    [Fact]
    public void CalculateContractionMRR_ShouldTrackDowngrades()
    {
        // Arrange
        var downgrades = new List<MrrChange>
        {
            new() { OldPrice = 99.90m, NewPrice = 49.90m, Type = MrrChangeType.Downgrade },
            new() { OldPrice = 49.90m, NewPrice = 29.90m, Type = MrrChangeType.Downgrade }
        };

        // Act
        var contractionMrr = downgrades
            .Where(d => d.Type == MrrChangeType.Downgrade)
            .Sum(d => d.OldPrice - d.NewPrice);

        // Assert
        contractionMrr.Should().Be(70.00m);
    }

    [Fact]
    public void CalculateNetNewMRR_ShouldIncludeAllComponents()
    {
        // Arrange
        var newMrr = 150.00m;        // New subscriptions
        var expansionMrr = 50.00m;    // Upgrades
        var contractionMrr = 30.00m;  // Downgrades
        var churnMrr = 20.00m;        // Cancellations

        // Act
        var netNewMrr = newMrr + expansionMrr - contractionMrr - churnMrr;

        // Assert
        netNewMrr.Should().Be(150.00m);
    }

    [Fact]
    public void CalculateARPU_ShouldReturnAverageRevenuePerUser()
    {
        // Arrange
        var totalMrr = 5000.00m;
        var activeUsers = 100;

        // Act
        var arpu = totalMrr / activeUsers;

        // Assert
        arpu.Should().Be(50.00m);
    }

    [Fact]
    public void CalculateLTV_WithChurnRate_ShouldReturnLifetimeValue()
    {
        // Arrange
        var arpu = 50.00m;
        var monthlyChurnRate = 0.05m; // 5%

        // Act
        var ltv = arpu / monthlyChurnRate;

        // Assert
        ltv.Should().Be(1000.00m);
    }

    [Fact]
    public void GroupMRRByPlan_ShouldShowDistribution()
    {
        // Arrange
        var subscriptions = new List<MrrSubscription>
        {
            new() { PlanName = "Basic", PlanPrice = 29.90m, Status = SubscriptionStatus.Active },
            new() { PlanName = "Basic", PlanPrice = 29.90m, Status = SubscriptionStatus.Active },
            new() { PlanName = "Pro", PlanPrice = 49.90m, Status = SubscriptionStatus.Active },
            new() { PlanName = "Pro", PlanPrice = 49.90m, Status = SubscriptionStatus.Active },
            new() { PlanName = "Pro", PlanPrice = 49.90m, Status = SubscriptionStatus.Active }
        };

        // Act
        var mrrByPlan = subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active)
            .GroupBy(s => s.PlanName)
            .Select(g => new
            {
                Plan = g.Key,
                TotalMrr = g.Sum(s => s.PlanPrice),
                Count = g.Count()
            })
            .ToList();

        // Assert
        mrrByPlan.Should().HaveCount(2);
        mrrByPlan.First(p => p.Plan == "Basic").TotalMrr.Should().Be(59.80m);
        mrrByPlan.First(p => p.Plan == "Basic").Count.Should().Be(2);
        mrrByPlan.First(p => p.Plan == "Pro").TotalMrr.Should().Be(149.70m);
        mrrByPlan.First(p => p.Plan == "Pro").Count.Should().Be(3);
    }
}

public class MrrSubscription
{
    public string PlanName { get; set; } = string.Empty;
    public decimal PlanPrice { get; set; }
    public BillingCycle BillingCycle { get; set; }
    public SubscriptionStatus Status { get; set; }
}

public class MrrChange
{
    public decimal OldPrice { get; set; }
    public decimal NewPrice { get; set; }
    public MrrChangeType Type { get; set; }
}

public enum MrrChangeType
{
    NewSubscription,
    Upgrade,
    Downgrade,
    Cancellation,
    Reactivation
}
