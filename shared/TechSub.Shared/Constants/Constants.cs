namespace TechSub.Shared.Constants;

public static class Headers
{
    public const string RequestId = "X-Request-ID";
    public const string CorrelationId = "X-Correlation-ID";
    public const string UserId = "X-User-ID";
    public const string IdempotencyKey = "Idempotency-Key";
}

public static class RabbitMqConstants
{
    public const string Exchange = "techsub.events";
    public const string ExchangeType = "topic";
    
    public static class Queues
    {
        public const string Subscriptions = "subscriptions.events";
        public const string Billing = "billing.events";
        public const string Notifications = "notifications.events";
        public const string DeadLetter = "dead.letter.queue";
    }
    
    public static class RoutingKeys
    {
        // Subscription events
        public const string SubscriptionCreated = "subscription.created";
        public const string SubscriptionStatusChanged = "subscription.status.changed";
        public const string SubscriptionCanceled = "subscription.canceled";
        
        // Payment events
        public const string PaymentSucceeded = "payment.succeeded";
        public const string PaymentFailed = "payment.failed";
        public const string RefundProcessed = "refund.processed";
        
        // User events
        public const string UserRegistered = "user.registered";
        public const string PaymentMethodAdded = "payment.method.added";
    }
}

public static class PolicyNames
{
    public const string Authenticated = "Authenticated";
    public const string AdminOnly = "AdminOnly";
}
