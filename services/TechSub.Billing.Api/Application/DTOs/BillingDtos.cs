namespace TechSub.Billing.Api.Application.DTOs;

// Payment DTOs
public class ProcessPaymentDto
{
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string? SubscriptionId { get; set; }
    public string PaymentMethod { get; set; } = "credit_card";
    public PaymentDetailsInfo? PaymentDetails { get; set; }
    public string? Description { get; set; }
}

public class PaymentDetailsInfo
{
    public string? CardNumber { get; set; }
    public string? CardHolderName { get; set; }
    public string? ExpiryMonth { get; set; }
    public string? ExpiryYear { get; set; }
    public string? CVV { get; set; }
}

public class PaymentResponseDto
{
    public Guid TransactionId { get; set; }
    public bool Success { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
    public decimal Amount { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorDescription { get; set; }
}

public class PaymentHistoryDto
{
    public Guid TransactionId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Status { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class PaymentDetailsDto
{
    public Guid TransactionId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Status { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? SubscriptionId { get; set; }
    public string? InvoiceId { get; set; }
    public RefundInfo? RefundInfo { get; set; }
}

public class RefundInfo
{
    public decimal RefundedAmount { get; set; }
    public DateTime RefundedAt { get; set; }
    public string RefundReason { get; set; } = string.Empty;
}

public class RefundRequestDto
{
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class RefundResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public decimal RefundedAmount { get; set; }
    public DateTime RefundedAt { get; set; }
}

// Invoice DTOs
public class InvoiceDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime IssueDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public Guid? PaymentTransactionId { get; set; }
}

public class InvoiceDetailsDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Status { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? PaidAt { get; set; }
    public List<InvoiceLineItem> LineItems { get; set; } = new();
    public BillingInfo BillingInfo { get; set; } = new();
}

public class InvoiceLineItem
{
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Total { get; set; }
}

public class BillingInfo
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? ZipCode { get; set; }
    public string? Country { get; set; }
}

public class GenerateInvoiceDto
{
    public string? UserId { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public List<InvoiceLineItem>? LineItems { get; set; }
    public DateTime? DueDate { get; set; }
}

public class MarkInvoicePaidDto
{
    public Guid PaymentTransactionId { get; set; }
    public DateTime PaidAt { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
}

public class CreateInvoiceDto
{
    public Guid UserId { get; set; }
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public List<InvoiceLineItem>? LineItems { get; set; }
    public DateTime? DueDate { get; set; }
}

public class MarkInvoiceAsPaidDto
{
    public Guid PaymentTransactionId { get; set; }
    public DateTime PaidAt { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
}
