namespace TechSub.Shared.Events;

public abstract class IntegrationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public string EventType => GetType().Name;
}

// Subscription Events
public class SubscriptionCreatedEvent : IntegrationEvent
{
    public Guid SubscriptionId { get; set; }
    public Guid UserId { get; set; }
    public Guid PlanId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Cycle { get; set; } = string.Empty;
    public DateTime? TrialEndsAt { get; set; }
}

public class SubscriptionStatusChangedEvent : IntegrationEvent
{
    public Guid SubscriptionId { get; set; }
    public string OldStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public class SubscriptionCanceledEvent : IntegrationEvent
{
    public Guid SubscriptionId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CanceledAt { get; set; }
    public DateTime EffectiveDate { get; set; }
}

// Payment Events
public class PaymentSucceededEvent : IntegrationEvent
{
    public Guid TransactionId { get; set; }
    public Guid SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
}

public class PaymentFailedEvent : IntegrationEvent
{
    public Guid TransactionId { get; set; }
    public Guid SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string FailureReason { get; set; } = string.Empty;
}

public class RefundProcessedEvent : IntegrationEvent
{
    public Guid TransactionId { get; set; }
    public Guid SubscriptionId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
}

// User Events
public class UserRegisteredEvent : IntegrationEvent
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
}

public class PaymentMethodAddedEvent : IntegrationEvent
{
    public Guid SubscriptionId { get; set; }
    public Guid UserId { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Last4 { get; set; } = string.Empty;
}
