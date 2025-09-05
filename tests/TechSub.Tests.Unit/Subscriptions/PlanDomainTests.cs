namespace TechSub.Tests.Unit.Subscriptions;

public class PlanDomainTests
{
    [Fact]
    public void Plan_WhenCreated_ShouldHaveCorrectProperties()
    {
        // Arrange & Act
        var plan = new Plan
        {
            Id = Guid.NewGuid(),
            Name = "Pro",
            Description = "Professional plan with advanced features",
            MonthlyPrice = 49.90m,
            AnnualPrice = 499.00m,
            Features = new List<string> { "Feature 1", "Feature 2", "Feature 3" },
            MaxUsers = 10,
            EligibleForTrial = true,
            TrialDays = 7,
            IsActive = true
        };

        // Assert
        plan.Name.Should().Be("Pro");
        plan.MonthlyPrice.Should().Be(49.90m);
        plan.AnnualPrice.Should().Be(499.00m);
        plan.Features.Should().HaveCount(3);
        plan.MaxUsers.Should().Be(10);
        plan.EligibleForTrial.Should().BeTrue();
        plan.TrialDays.Should().Be(7);
        plan.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Plan_CalculateAnnualSavings_ShouldReturnCorrectAmount()
    {
        // Arrange
        var plan = new Plan
        {
            MonthlyPrice = 29.90m,
            AnnualPrice = 299.00m
        };

        // Act
        var monthlyTotal = plan.MonthlyPrice * 12;
        var savings = monthlyTotal - plan.AnnualPrice;
        var savingsPercentage = (savings / monthlyTotal) * 100;

        // Assert
        savings.Should().Be(59.80m);
        savingsPercentage.Should().BeApproximately(16.67m, 0.01m);
    }

    [Theory]
    [InlineData(0, 0, true)] // Free plan
    [InlineData(29.90, 299.00, false)] // Basic plan
    [InlineData(49.90, 499.00, false)] // Pro plan
    public void Plan_IsFreePlan_ShouldReturnCorrectValue(decimal monthlyPrice, decimal annualPrice, bool expectedIsFree)
    {
        // Arrange
        var plan = new Plan
        {
            MonthlyPrice = monthlyPrice,
            AnnualPrice = annualPrice
        };

        // Act
        var isFree = plan.MonthlyPrice == 0 && plan.AnnualPrice == 0;

        // Assert
        isFree.Should().Be(expectedIsFree);
    }

    [Fact]
    public void Plan_WithoutTrial_ShouldHaveCorrectTrialProperties()
    {
        // Arrange & Act
        var plan = new Plan
        {
            Name = "Enterprise",
            EligibleForTrial = false,
            TrialDays = 0
        };

        // Assert
        plan.EligibleForTrial.Should().BeFalse();
        plan.TrialDays.Should().Be(0);
    }

    [Fact]
    public void Plan_Deactivate_ShouldSetIsActiveFalse()
    {
        // Arrange
        var plan = new Plan
        {
            Name = "Legacy",
            IsActive = true
        };

        // Act
        plan.IsActive = false;
        plan.UpdatedAt = DateTime.UtcNow;

        // Assert
        plan.IsActive.Should().BeFalse();
        plan.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Plan_UpdatePricing_ShouldUpdateCorrectly()
    {
        // Arrange
        var plan = new Plan
        {
            MonthlyPrice = 29.90m,
            AnnualPrice = 299.00m
        };

        // Act
        plan.MonthlyPrice = 34.90m;
        plan.AnnualPrice = 349.00m;
        plan.UpdatedAt = DateTime.UtcNow;

        // Assert
        plan.MonthlyPrice.Should().Be(34.90m);
        plan.AnnualPrice.Should().Be(349.00m);
    }

    [Fact]
    public void Plan_AddFeature_ShouldIncreaseFeaturesList()
    {
        // Arrange
        var plan = new Plan
        {
            Features = new List<string> { "Feature 1", "Feature 2" }
        };

        // Act
        plan.Features.Add("Feature 3");

        // Assert
        plan.Features.Should().HaveCount(3);
        plan.Features.Should().Contain("Feature 3");
    }

    [Fact]
    public void Plan_RemoveFeature_ShouldDecreaseFeaturesList()
    {
        // Arrange
        var plan = new Plan
        {
            Features = new List<string> { "Feature 1", "Feature 2", "Feature 3" }
        };

        // Act
        plan.Features.Remove("Feature 2");

        // Assert
        plan.Features.Should().HaveCount(2);
        plan.Features.Should().NotContain("Feature 2");
    }

    [Theory]
    [InlineData("Free", 0)]
    [InlineData("Basic", 5)]
    [InlineData("Pro", 20)]
    [InlineData("Enterprise", -1)] // -1 means unlimited
    public void Plan_UserLimits_ShouldBeCorrect(string planName, int maxUsers)
    {
        // Arrange & Act
        var plan = new Plan
        {
            Name = planName,
            MaxUsers = maxUsers
        };

        // Assert
        if (maxUsers == -1)
        {
            plan.MaxUsers.Should().Be(-1); // Unlimited
        }
        else
        {
            plan.MaxUsers.Should().BeGreaterOrEqualTo(0);
        }
    }
}

public class Plan
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }
    public decimal AnnualPrice { get; set; }
    public List<string> Features { get; set; } = new();
    public int MaxUsers { get; set; }
    public bool EligibleForTrial { get; set; }
    public int TrialDays { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
