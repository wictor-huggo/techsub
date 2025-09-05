using System.Text;
using TechSub.Billing.Api.Application.DTOs;
using TechSub.Billing.Api.Application.Interfaces;
using TechSub.Billing.Api.Domain.Entities;
using TechSub.Billing.Api.Infrastructure.Data.Repositories;
using TechSub.Shared.Exceptions;

namespace TechSub.Billing.Api.Application.Services;

public class EnhancedInvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IPaymentService _paymentService;
    private readonly ILogger<EnhancedInvoiceService> _logger;

    public EnhancedInvoiceService(
        IInvoiceRepository invoiceRepository,
        IPaymentService paymentService,
        ILogger<EnhancedInvoiceService> logger)
    {
        _invoiceRepository = invoiceRepository;
        _paymentService = paymentService;
        _logger = logger;
    }

    // IInvoiceService implementation
    public async Task<IEnumerable<InvoiceDto>> GetUserInvoicesAsync(string userId, int pageNumber, int pageSize)
    {
        if (!Guid.TryParse(userId, out var userGuid))
        {
            throw new ArgumentException("Invalid user ID format");
        }
        
        var invoices = await _invoiceRepository.GetByUserIdAsync(userId, pageNumber, pageSize);
        return invoices.Select(MapToDto).ToList();
    }

    public async Task<InvoiceDetailsDto?> GetInvoiceDetailsAsync(Guid invoiceId, string userId)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
        if (invoice == null || invoice.UserId.ToString() != userId)
        {
            return null;
        }

        return MapToDetailsDto(invoice);
    }

    public async Task<InvoiceDto> GenerateInvoiceAsync(GenerateInvoiceDto request)
    {
        if (!Guid.TryParse(request.UserId, out var userGuid))
        {
            throw new ArgumentException("Invalid user ID format");
        }

        var invoice = new Invoice(userGuid, request.Amount, request.Description);

        if (request.LineItems != null)
        {
            foreach (var item in request.LineItems)
            {
                invoice.AddLineItem(item.Description, item.Quantity, item.UnitPrice);
            }
        }

        if (request.DueDate.HasValue)
        {
            invoice.SetDueDate(request.DueDate.Value);
        }

        await _invoiceRepository.CreateAsync(invoice);

        _logger.LogInformation("Invoice created: {InvoiceId} for user: {UserId} amount: {Amount}",
            invoice.Id, userGuid, request.Amount);

        return MapToDto(invoice);
    }

    public async Task<byte[]?> GetInvoicePdfAsync(Guid invoiceId, string userId)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
        if (invoice == null || invoice.UserId.ToString() != userId)
        {
            return null;
        }

        // Simple PDF generation (in production, use a proper PDF library)
        var content = GenerateInvoicePdfContent(invoice);
        return Encoding.UTF8.GetBytes(content);
    }

    public async Task<InvoiceDto?> MarkInvoiceAsPaidAsync(Guid invoiceId, string userId, MarkInvoicePaidDto request)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
        if (invoice == null || invoice.UserId.ToString() != userId)
        {
            return null;
        }

        invoice.MarkAsPaid(request.PaymentTransactionId, request.PaidAt, request.PaymentMethod);
        await _invoiceRepository.UpdateAsync(invoice);

        _logger.LogInformation("Invoice marked as paid: {InvoiceId} with transaction: {TransactionId}",
            invoiceId, request.PaymentTransactionId);

        return MapToDto(invoice);
    }

    // Additional methods for internal use
    public async Task<InvoiceDto> CreateInvoiceAsync(Guid userId, CreateInvoiceDto dto)
    {
        var invoice = new Invoice(userId, dto.Amount, dto.Description);

        if (dto.LineItems != null)
        {
            foreach (var item in dto.LineItems)
            {
                invoice.AddLineItem(item.Description, item.Quantity, item.UnitPrice);
            }
        }

        if (dto.DueDate.HasValue)
        {
            invoice.SetDueDate(dto.DueDate.Value);
        }

        await _invoiceRepository.CreateAsync(invoice);

        _logger.LogInformation("Invoice created: {InvoiceId} for user: {UserId} amount: {Amount}",
            invoice.Id, userId, dto.Amount);

        return MapToDto(invoice);
    }

    /// <summary>
    /// Creates invoice automatically for subscription billing
    /// Called when trial expires or recurring billing is due
    /// </summary>
    public async Task<InvoiceDto> CreateSubscriptionInvoiceAsync(
        Guid subscriptionId,
        Guid userId,
        decimal amount,
        string planName,
        DateTime periodStart,
        DateTime periodEnd)
    {
        var description = $"Subscription: {planName} ({periodStart:yyyy-MM-dd} to {periodEnd:yyyy-MM-dd})";

        var invoice = new Invoice(userId, amount, description);
        invoice.AddLineItem($"{planName} Subscription", 1, amount);
        invoice.SetDueDate(DateTime.UtcNow.AddDays(7)); // 7 days to pay

        // Add subscription metadata
        invoice.AddMetadata("SubscriptionId", subscriptionId.ToString());
        invoice.AddMetadata("PeriodStart", periodStart.ToString("O"));
        invoice.AddMetadata("PeriodEnd", periodEnd.ToString("O"));

        await _invoiceRepository.CreateAsync(invoice);

        _logger.LogInformation("Subscription invoice created: {InvoiceId} for subscription: {SubscriptionId} amount: {Amount}",
            invoice.Id, subscriptionId, amount);

        return MapToDto(invoice);
    }

    public async Task<InvoiceDto?> GetInvoiceByIdAsync(Guid invoiceId)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
        return invoice != null ? MapToDto(invoice) : null;
    }

    public async Task<InvoiceDto> MarkAsPaidAsync(Guid invoiceId, MarkInvoiceAsPaidDto dto)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
        if (invoice == null)
        {
            throw new NotFoundException("Invoice not found");
        }

        invoice.MarkAsPaid(dto.PaymentTransactionId, dto.PaidAt, dto.PaymentMethod);
        await _invoiceRepository.UpdateAsync(invoice);

        _logger.LogInformation("Invoice marked as paid: {InvoiceId} with transaction: {TransactionId}",
            invoiceId, dto.PaymentTransactionId);

        return MapToDto(invoice);
    }

    private string GenerateInvoicePdfContent(Invoice invoice)
    {
        return $"""
        TECHSUB INVOICE
        ===============

        Invoice #: {invoice.InvoiceNumber}
        Date: {invoice.CreatedAt:yyyy-MM-dd}
        Due Date: {invoice.DueDate:yyyy-MM-dd}
        Status: {invoice.Status}

        Amount: ${invoice.Amount:F2}
        Description: {invoice.Description}

        Generated at: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss UTC}
        """;
    }

    private InvoiceDto MapToDto(Invoice invoice)
    {
        return new InvoiceDto
        {
            Id = invoice.Id,
            UserId = invoice.UserId,
            InvoiceNumber = invoice.InvoiceNumber,
            Amount = invoice.Amount,
            Status = invoice.Status.ToString(),
            Description = invoice.Description,
            IssueDate = invoice.IssueDate,
            DueDate = invoice.DueDate,
            CreatedAt = invoice.CreatedAt,
            PaidAt = invoice.PaidAt,
            PaymentTransactionId = invoice.PaymentTransactionId
        };
    }

    private InvoiceDetailsDto MapToDetailsDto(Invoice invoice)
    {
        return new InvoiceDetailsDto
        {
            Id = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            Amount = invoice.Amount,
            TaxAmount = invoice.TaxAmount,
            TotalAmount = invoice.TotalAmount,
            Currency = invoice.Currency,
            Status = invoice.Status.ToString(),
            IssueDate = invoice.IssueDate,
            DueDate = invoice.DueDate,
            PaidAt = invoice.PaidAt,
            LineItems = invoice.LineItems?.Select(li => new InvoiceLineItem
            {
                Description = li.Description,
                Quantity = li.Quantity,
                UnitPrice = li.UnitPrice,
                Total = li.Total
            }).ToList() ?? new List<InvoiceLineItem>(),
            BillingInfo = new BillingInfo
            {
                Name = invoice.BillingName ?? string.Empty,
                Email = invoice.BillingEmail ?? string.Empty,
                Address = invoice.BillingAddress,
                City = invoice.BillingCity,
                State = invoice.BillingState,
                ZipCode = invoice.BillingZipCode,
                Country = invoice.BillingCountry
            }
        };
    }
}
