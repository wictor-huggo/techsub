namespace TechSub.Shared.Domain;

public enum BillingCycle
{
    Monthly,
    Annual
}

public enum SubscriptionStatus
{
    Trial,
    Active,
    PastDue,
    Cancelled,
    Expired,
    Paused
}

public enum PaymentStatus
{
    Pending,
    Processing,
    Succeeded,
    Failed,
    Cancelled,
    Refunded,
    PartiallyRefunded
}

public enum PaymentMethod
{
    CreditCard,
    DebitCard,
    Pix,
    Boleto
}
