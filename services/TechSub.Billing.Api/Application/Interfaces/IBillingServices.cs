using TechSub.Billing.Api.Application.DTOs;

namespace TechSub.Billing.Api.Application.Interfaces;

public interface IPaymentService
{
    Task<PaymentResponseDto> ProcessPaymentAsync(ProcessPaymentDto request);
    Task<IEnumerable<PaymentHistoryDto>> GetPaymentHistoryAsync(string userId);
    Task<PaymentDetailsDto?> GetPaymentDetailsAsync(Guid transactionId, string userId);
    Task<RefundResponseDto> ProcessRefundAsync(Guid transactionId, string userId, RefundRequestDto request);
}

public interface IInvoiceService
{
    Task<IEnumerable<InvoiceDto>> GetUserInvoicesAsync(string userId, int pageNumber, int pageSize);
    Task<InvoiceDetailsDto?> GetInvoiceDetailsAsync(Guid invoiceId, string userId);
    Task<InvoiceDto> GenerateInvoiceAsync(GenerateInvoiceDto request);
    Task<byte[]?> GetInvoicePdfAsync(Guid invoiceId, string userId);
    Task<InvoiceDto?> MarkInvoiceAsPaidAsync(Guid invoiceId, string userId, MarkInvoicePaidDto request);
}
