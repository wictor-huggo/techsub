using TechSub.Shared.Domain;

namespace TechSub.Subscriptions.Api.Application.DTOs;

// Plan DTOs
public class PlanDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }
    public decimal AnnualPrice { get; set; }
    public bool IsTrialEligible { get; set; }
    public int TrialDays { get; set; }
    public bool IsActive { get; set; }
}

public class CreatePlanDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal MonthlyPrice { get; set; }
    public decimal AnnualPrice { get; set; }
    public bool IsTrialEligible { get; set; } = true;
    public int TrialDays { get; set; } = 7;
}

// Subscription DTOs
public class SubscriptionDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string BillingCycle { get; set; } = string.Empty;
    public decimal CurrentPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? TrialStartAt { get; set; }
    public DateTime? TrialEndAt { get; set; }
    public DateTime? NextBillingDate { get; set; }
    public DateTime? CanceledAt { get; set; }
    public DateTime? EffectiveEndDate { get; set; }
    public bool HasPaymentMethod { get; set; }
    public int TrialDaysRemaining { get; set; }
    public bool IsTrialActive { get; set; }
}

public class CreateSubscriptionDto
{
    public Guid PlanId { get; set; }
    public BillingCycle BillingCycle { get; set; }
}

public class CreateSubscriptionRequest
{
    public string PlanId { get; set; } = string.Empty;
    public string BillingCycle { get; set; } = string.Empty;
}

public class ChangePlanDto
{
    public Guid PlanId { get; set; }
    public BillingCycle BillingCycle { get; set; }
}

public class AddPaymentMethodDto
{
    public string Brand { get; set; } = string.Empty;
    public string Last4 { get; set; } = string.Empty;
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
}

// Report DTOs
public class MrrReportDto
{
    public decimal TotalMrr { get; set; }
    public decimal Growth { get; set; }
    public int ActiveSubscriptions { get; set; }
    public int TrialSubscriptions { get; set; }
    public string Currency { get; set; } = "BRL";
    public DateTime CalculatedAt { get; set; }
    public List<PlanMrrDto> BreakdownByPlan { get; set; } = new();
}

public class PlanMrrDto
{
    public Guid PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public decimal Mrr { get; set; }
    public int ActiveSubscriptions { get; set; }
}

public class SubscriptionReportDto
{
    public List<PlanSubscriptionCountDto> ActiveByPlan { get; set; } = new();
    public int TotalActiveSubscriptions { get; set; }
    public int TotalTrialSubscriptions { get; set; }
    public int TotalCancelledThisMonth { get; set; }
    public DateTime GeneratedAt { get; set; }
}

public class PlanSubscriptionCountDto
{
    public Guid PlanId { get; set; }
    public string PlanName { get; set; } = string.Empty;
    public int ActiveCount { get; set; }
    public int TrialCount { get; set; }
}
