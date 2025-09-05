using TechSub.Billing.Api.Application.DTOs;
using TechSub.Billing.Api.Application.Interfaces;
using TechSub.Billing.Api.Domain.Entities;
using TechSub.Billing.Api.Infrastructure.Data.Repositories;

namespace TechSub.Billing.Api.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ILogger<InvoiceService> _logger;
    
    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        ILogger<InvoiceService> logger)
    {
        _invoiceRepository = invoiceRepository;
        _logger = logger;
    }

    public async Task<IEnumerable<InvoiceDto>> GetUserInvoicesAsync(string userId, int pageNumber, int pageSize)
    {
        var invoices = await _invoiceRepository.GetByUserIdAsync(userId, pageNumber, pageSize);
        
        return invoices.Select(i => new InvoiceDto
        {
            Id = i.Id,
            UserId = i.UserId,
            InvoiceNumber = i.InvoiceNumber,
            Amount = i.Amount,
            Currency = i.Currency,
            Status = i.Status.ToString(),
            Description = i.Description,
            IssueDate = i.IssueDate,
            DueDate = i.DueDate,
            CreatedAt = i.CreatedAt,
            PaidAt = i.PaidAt,
            PaymentTransactionId = i.PaymentTransactionId
        });
    }

    public async Task<InvoiceDetailsDto?> GetInvoiceDetailsAsync(Guid invoiceId, string userId)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
        
        if (!Guid.TryParse(userId, out var userGuid) || invoice == null || invoice.UserId != userGuid)
        {
            return null;
        }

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

    public async Task<InvoiceDto> GenerateInvoiceAsync(GenerateInvoiceDto request)
    {
        if (!Guid.TryParse(request.UserId, out var userGuid))
        {
            throw new ArgumentException("Invalid user ID format");
        }

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = GenerateInvoiceNumber(),
            UserId = userGuid,
            Amount = request.Amount,
            TaxAmount = request.Amount * 0.1m, // 10% tax
            TotalAmount = request.Amount * 1.1m,
            Currency = "BRL",
            Status = InvoiceStatus.Pending,
            IssueDate = DateTime.UtcNow,
            DueDate = request.DueDate ?? DateTime.UtcNow.AddDays(30),
            Description = request.Description,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (request.LineItems != null && request.LineItems.Any())
        {
            invoice.LineItems = request.LineItems.Select(li => new InvoiceLineItemEntity
            {
                Id = Guid.NewGuid(),
                InvoiceId = invoice.Id,
                Description = li.Description,
                Quantity = li.Quantity,
                UnitPrice = li.UnitPrice,
                Total = li.Total
            }).ToList();
        }

        await _invoiceRepository.CreateAsync(invoice);
        
        _logger.LogInformation("Invoice generated. InvoiceId: {InvoiceId}, Amount: {Amount}", 
            invoice.Id, invoice.TotalAmount);

        return new InvoiceDto
        {
            Id = invoice.Id,
            UserId = invoice.UserId,
            InvoiceNumber = invoice.InvoiceNumber,
            Amount = invoice.TotalAmount,
            Currency = invoice.Currency,
            Status = invoice.Status.ToString(),
            Description = invoice.Description,
            IssueDate = invoice.IssueDate,
            DueDate = invoice.DueDate,
            CreatedAt = invoice.CreatedAt,
            PaidAt = invoice.PaidAt,
            PaymentTransactionId = invoice.PaymentTransactionId
        };
    }

    public async Task<byte[]?> GetInvoicePdfAsync(Guid invoiceId, string userId)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);
        
        if (!Guid.TryParse(userId, out var userGuid) || invoice == null || invoice.UserId != userGuid)
        {
            return null;
        }

        // Simulação de geração de PDF
        // Em produção, usar uma biblioteca como iTextSharp ou similar
        var pdfContent = $@"
            INVOICE
            ==================
            Invoice Number: {invoice.InvoiceNumber}
            Issue Date: {invoice.IssueDate:yyyy-MM-dd}
            Due Date: {invoice.DueDate:yyyy-MM-dd}
            
            Amount: {invoice.Currency} {invoice.Amount:F2}
            Tax: {invoice.Currency} {invoice.TaxAmount:F2}
            Total: {invoice.Currency} {invoice.TotalAmount:F2}
            
            Status: {invoice.Status}
            ==================
        ";

        return System.Text.Encoding.UTF8.GetBytes(pdfContent);
    }

    public async Task<InvoiceDto?> MarkInvoiceAsPaidAsync(Guid invoiceId, string userId, MarkInvoicePaidDto request)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(invoiceId);

        if (!Guid.TryParse(userId, out var userGuid) || invoice == null || invoice.UserId != userGuid)
        {
            return null;
        }

        if (invoice.Status == InvoiceStatus.Paid)
        {
            _logger.LogWarning("Invoice already paid. InvoiceId: {InvoiceId}", invoiceId);
            return MapToDto(invoice);
        }

        invoice.Status = InvoiceStatus.Paid;
        invoice.PaidAt = request.PaidAt;
        invoice.PaymentTransactionId = request.PaymentTransactionId;
        invoice.PaymentMethod = request.PaymentMethod;
        invoice.UpdatedAt = DateTime.UtcNow;

        await _invoiceRepository.UpdateAsync(invoice);
        
        _logger.LogInformation("Invoice marked as paid. InvoiceId: {InvoiceId}, TransactionId: {TransactionId}", 
            invoiceId, request.PaymentTransactionId);

        return MapToDto(invoice);
    }

    private InvoiceDto MapToDto(Invoice invoice)
    {
        return new InvoiceDto
        {
            Id = invoice.Id,
            UserId = invoice.UserId,
            InvoiceNumber = invoice.InvoiceNumber,
            Amount = invoice.TotalAmount,
            Currency = invoice.Currency,
            Status = invoice.Status.ToString(),
            Description = invoice.Description,
            IssueDate = invoice.IssueDate,
            DueDate = invoice.DueDate,
            CreatedAt = invoice.CreatedAt,
            PaidAt = invoice.PaidAt,
            PaymentTransactionId = invoice.PaymentTransactionId
        };
    }

    private string GenerateInvoiceNumber()
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd");
        var random = new Random().Next(1000, 9999);
        return $"INV-{timestamp}-{random}";
    }
}
