using Microsoft.EntityFrameworkCore;
using TechSub.Billing.Api.Domain.Entities;

namespace TechSub.Billing.Api.Infrastructure.Data.Repositories;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id);
    Task<IEnumerable<Payment>> GetByUserIdAsync(string userId);
    Task<Payment> CreateAsync(Payment payment);
    Task<Payment> UpdateAsync(Payment payment);
    Task<bool> DeleteAsync(Guid id);
}

public class PaymentRepository : IPaymentRepository
{
    private readonly BillingDbContext _context;
    private readonly ILogger<PaymentRepository> _logger;

    public PaymentRepository(BillingDbContext context, ILogger<PaymentRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Payment?> GetByIdAsync(Guid id)
    {
        return await _context.Payments
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<IEnumerable<Payment>> GetByUserIdAsync(string userId)
    {
        return await _context.Payments
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.ProcessedAt)
            .ToListAsync();
    }

    public async Task<Payment> CreateAsync(Payment payment)
    {
        _context.Payments.Add(payment);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Payment created: {PaymentId}", payment.Id);
        return payment;
    }

    public async Task<Payment> UpdateAsync(Payment payment)
    {
        _context.Payments.Update(payment);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Payment updated: {PaymentId}", payment.Id);
        return payment;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var payment = await GetByIdAsync(id);
        if (payment == null)
        {
            return false;
        }

        _context.Payments.Remove(payment);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Payment deleted: {PaymentId}", id);
        return true;
    }
}

public interface IInvoiceRepository
{
    Task<Invoice?> GetByIdAsync(Guid id);
    Task<IEnumerable<Invoice>> GetByUserIdAsync(string userId, int pageNumber, int pageSize);
    Task<Invoice> AddAsync(Invoice invoice);
    Task<Invoice> CreateAsync(Invoice invoice);
    Task<Invoice> UpdateAsync(Invoice invoice);
    Task<bool> DeleteAsync(Guid id);
}

public class InvoiceRepository : IInvoiceRepository
{
    private readonly BillingDbContext _context;
    private readonly ILogger<InvoiceRepository> _logger;

    public InvoiceRepository(BillingDbContext context, ILogger<InvoiceRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Invoice?> GetByIdAsync(Guid id)
    {
        return await _context.Invoices
            .Include(i => i.LineItems)
            .FirstOrDefaultAsync(i => i.Id == id);
    }

    public async Task<IEnumerable<Invoice>> GetByUserIdAsync(string userId, int pageNumber, int pageSize)
    {
        // Parse userId to Guid
        if (!Guid.TryParse(userId, out var userGuid))
        {
            return new List<Invoice>();
        }
        
        return await _context.Invoices
            .Where(i => i.UserId == userGuid)
            .OrderByDescending(i => i.IssueDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<Invoice> AddAsync(Invoice invoice)
    {
        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Invoice added: {InvoiceId}", invoice.Id);
        return invoice;
    }

    public async Task<Invoice> CreateAsync(Invoice invoice)
    {
        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Invoice created: {InvoiceId}", invoice.Id);
        return invoice;
    }

    public async Task<Invoice> UpdateAsync(Invoice invoice)
    {
        _context.Invoices.Update(invoice);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Invoice updated: {InvoiceId}", invoice.Id);
        return invoice;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var invoice = await GetByIdAsync(id);
        if (invoice == null)
        {
            return false;
        }

        _context.Invoices.Remove(invoice);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Invoice deleted: {InvoiceId}", id);
        return true;
    }
}
