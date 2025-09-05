namespace TechSub.Billing.Api.Domain.Entities;

public class Payment
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Status { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SubscriptionId { get; set; }
    public string? InvoiceId { get; set; }
    
    // Refund info
    public DateTime? RefundedAt { get; set; }
    public decimal? RefundedAmount { get; set; }
    public string? RefundReason { get; set; }
    
    // Metadata
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class Invoice
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "BRL";
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateTime IssueDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? Description { get; set; }
    
    // Payment info
    public Guid? PaymentTransactionId { get; set; }
    public string? PaymentMethod { get; set; }
    
    // Billing info
    public string? BillingName { get; set; }
    public string? BillingEmail { get; set; }
    public string? BillingAddress { get; set; }
    public string? BillingCity { get; set; }
    public string? BillingState { get; set; }
    public string? BillingZipCode { get; set; }
    public string? BillingCountry { get; set; }
    
    // Line items
    public List<InvoiceLineItemEntity>? LineItems { get; set; }
    
    // Additional metadata
    public Dictionary<string, string> Metadata { get; set; } = new();
    
    // Timestamps
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    
    // Constructors
    public Invoice()
    {
        Id = Guid.NewGuid();
        InvoiceNumber = GenerateInvoiceNumber();
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        IssueDate = DateTime.UtcNow;
        LineItems = new List<InvoiceLineItemEntity>();
        Status = InvoiceStatus.Draft;
    }
    
    public Invoice(Guid userId, decimal amount, string description) : this()
    {
        UserId = userId;
        Amount = amount;
        Description = description;
        TotalAmount = amount;
    }
    
    // Methods
    public void AddLineItem(string description, int quantity, decimal unitPrice)
    {
        LineItems ??= new List<InvoiceLineItemEntity>();
        
        var lineItem = new InvoiceLineItemEntity
        {
            Id = Guid.NewGuid(),
            InvoiceId = Id,
            Description = description,
            Quantity = quantity,
            UnitPrice = unitPrice,
            Total = quantity * unitPrice
        };
        
        LineItems.Add(lineItem);
        RecalculateTotals();
    }
    
    public void SetDueDate(DateTime dueDate)
    {
        DueDate = dueDate;
        UpdatedAt = DateTime.UtcNow;
    }
    
    public void AddMetadata(string key, string value)
    {
        Metadata ??= new Dictionary<string, string>();
        Metadata[key] = value;
        UpdatedAt = DateTime.UtcNow;
    }
    
    public void MarkAsPaid(Guid transactionId, DateTime paidAt, string paymentMethod)
    {
        PaymentTransactionId = transactionId;
        PaidAt = paidAt;
        PaymentMethod = paymentMethod;
        Status = InvoiceStatus.Paid;
        UpdatedAt = DateTime.UtcNow;
    }
    
    private void RecalculateTotals()
    {
        if (LineItems != null && LineItems.Any())
        {
            Amount = LineItems.Sum(li => li.Total);
            TotalAmount = Amount + TaxAmount;
        }
    }
    
    private static string GenerateInvoiceNumber()
    {
        return $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..8].ToUpper()}";
    }
}

public enum InvoiceStatus
{
    Draft,
    Pending,
    Paid,
    Overdue,
    Canceled,
    Refunded
}

public class InvoiceLineItemEntity
{
    public Guid Id { get; set; }
    public Guid InvoiceId { get; set; }
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
    
    public Invoice? Invoice { get; set; }
}
