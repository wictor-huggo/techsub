using TechSub.Shared.Domain;

namespace TechSub.Subscriptions.Api.Domain.Entities;

public class Subscription
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid PlanId { get; private set; }
    public Plan Plan { get; private set; } = null!;
    public SubscriptionStatus Status { get; private set; }
    public BillingCycle BillingCycle { get; private set; }
    public decimal CurrentPrice { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? TrialStartAt { get; private set; }
    public DateTime? TrialEndAt { get; private set; }
    public DateTime? NextBillingDate { get; private set; }
    public DateTime? CanceledAt { get; private set; }
    public DateTime? EffectiveEndDate { get; private set; }
    public bool HasPaymentMethod { get; private set; }

    protected Subscription() { } // EF Core

    public Subscription(Guid userId, Guid planId, Plan plan, BillingCycle billingCycle)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        PlanId = planId;
        Plan = plan;
        BillingCycle = billingCycle;
        CurrentPrice = plan.GetPrice(billingCycle);
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;

        // Determinar se inicia em trial
        if (plan.IsTrialEligible && plan.TrialDays > 0)
        {
            StartTrial(plan.TrialDays);
        }
        else
        {
            Status = SubscriptionStatus.Active;
            SetNextBillingDate();
        }
    }

    public void StartTrial(int trialDays)
    {
        Status = SubscriptionStatus.Trial;
        TrialStartAt = DateTime.UtcNow;
        TrialEndAt = DateTime.UtcNow.AddDays(trialDays);
        NextBillingDate = TrialEndAt;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ActivateFromTrial()
    {
        if (Status != SubscriptionStatus.Trial)
            throw new InvalidOperationException("Subscription is not in trial");

        Status = SubscriptionStatus.Active;
        SetNextBillingDate();
        UpdatedAt = DateTime.UtcNow;
    }

    public void ConvertTrialToFree()
    {
        if (Status != SubscriptionStatus.Trial)
            throw new InvalidOperationException("Subscription is not in trial");

        // Esta lógica seria implementada para converter para plano Free
        Status = SubscriptionStatus.Active;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status == SubscriptionStatus.Cancelled)
            return;

        CanceledAt = DateTime.UtcNow;
        
        // Cancelamento efetivo no final do período pago
        if (NextBillingDate.HasValue)
        {
            EffectiveEndDate = NextBillingDate.Value;
        }
        else
        {
            EffectiveEndDate = DateTime.UtcNow;
            Status = SubscriptionStatus.Cancelled;
        }
        
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetPaymentMethodStatus(bool hasPaymentMethod)
    {
        HasPaymentMethod = hasPaymentMethod;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ProcessSuccessfulPayment(DateTime periodStart, DateTime periodEnd)
    {
        Status = SubscriptionStatus.Active;
        SetNextBillingDate();
        UpdatedAt = DateTime.UtcNow;
    }

    public void ProcessFailedPayment()
    {
        Status = SubscriptionStatus.PastDue;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsTrialActive()
    {
        return Status == SubscriptionStatus.Trial && 
               TrialEndAt.HasValue && 
               DateTime.UtcNow <= TrialEndAt.Value;
    }

    public bool IsTrialExpiring()
    {
        return Status == SubscriptionStatus.Trial && 
               TrialEndAt.HasValue && 
               TrialEndAt.Value <= DateTime.UtcNow.AddDays(1);
    }

    public int GetTrialDaysRemaining()
    {
        if (Status != SubscriptionStatus.Trial || !TrialEndAt.HasValue)
            return 0;

        return Math.Max(0, (TrialEndAt.Value - DateTime.UtcNow).Days);
    }

    private void SetNextBillingDate()
    {
        NextBillingDate = BillingCycle == BillingCycle.Monthly 
            ? DateTime.UtcNow.AddMonths(1)
            : DateTime.UtcNow.AddYears(1);
    }

    public void ChangePlan(Plan newPlan, BillingCycle newCycle)
    {
        PlanId = newPlan.Id;
        Plan = newPlan;
        BillingCycle = newCycle;
        CurrentPrice = newPlan.GetPrice(newCycle);
        SetNextBillingDate();
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsActive()
    {
        return Status == SubscriptionStatus.Active || Status == SubscriptionStatus.Trial;
    }
}
