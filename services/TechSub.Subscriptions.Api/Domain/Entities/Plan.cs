using TechSub.Shared.Domain;

namespace TechSub.Subscriptions.Api.Domain.Entities;

public class Plan
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal MonthlyPrice { get; private set; }
    public decimal AnnualPrice { get; private set; }
    public bool IsTrialEligible { get; private set; }
    public int TrialDays { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    protected Plan() { } // EF Core

    public Plan(string name, string description, decimal monthlyPrice, decimal annualPrice, 
                bool isTrialEligible = true, int trialDays = 7)
    {
        Id = Guid.NewGuid();
        Name = name;
        Description = description;
        MonthlyPrice = monthlyPrice;
        AnnualPrice = annualPrice;
        IsTrialEligible = isTrialEligible;
        TrialDays = trialDays;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdatePricing(decimal monthlyPrice, decimal annualPrice)
    {
        MonthlyPrice = monthlyPrice;
        AnnualPrice = annualPrice;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public decimal GetPrice(BillingCycle cycle) => cycle == BillingCycle.Monthly ? MonthlyPrice : AnnualPrice;
}
