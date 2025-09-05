using TechSub.Billing.Api.Application.DTOs;
using TechSub.Billing.Api.Application.Interfaces;
using TechSub.Billing.Api.Domain.Entities;
using TechSub.Billing.Api.Infrastructure.Data.Repositories;

namespace TechSub.Billing.Api.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly ILogger<PaymentService> _logger;
    private readonly Random _random = new();
    
    // Configuração da taxa de sucesso (90%)
    private const double SUCCESS_RATE = 0.9;

    public PaymentService(
        IPaymentRepository paymentRepository,
        ILogger<PaymentService> logger)
    {
        _paymentRepository = paymentRepository;
        _logger = logger;
    }

    public async Task<PaymentResponseDto> ProcessPaymentAsync(ProcessPaymentDto request)
    {
        // Simula processamento com 90% de sucesso
        var isSuccess = _random.NextDouble() < SUCCESS_RATE;
        
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            Amount = request.Amount,
            Currency = request.Currency,
            PaymentMethod = request.PaymentMethod,
            Description = request.Description,
            SubscriptionId = request.SubscriptionId,
            ProcessedAt = DateTime.UtcNow,
            Status = isSuccess ? "Success" : "Failed"
        };

        // Salva o pagamento no banco
        await _paymentRepository.CreateAsync(payment);

        if (isSuccess)
        {
            _logger.LogInformation("Payment processed successfully. TransactionId: {TransactionId}, Amount: {Amount}", 
                payment.Id, payment.Amount);
            
            return new PaymentResponseDto
            {
                TransactionId = payment.Id,
                Success = true,
                Status = "Success",
                Message = "Payment processed successfully",
                ProcessedAt = payment.ProcessedAt,
                Amount = payment.Amount
            };
        }
        else
        {
            // Gera diferentes tipos de erro para simular cenários reais
            var errorTypes = new[]
            {
                ("INSUFFICIENT_FUNDS", "Insufficient funds in the account"),
                ("CARD_DECLINED", "Card declined by the issuer"),
                ("INVALID_CARD", "Invalid card information"),
                ("PROCESSING_ERROR", "Error processing payment"),
                ("GATEWAY_TIMEOUT", "Payment gateway timeout")
            };
            
            var error = errorTypes[_random.Next(errorTypes.Length)];
            
            _logger.LogWarning("Payment failed. TransactionId: {TransactionId}, Error: {ErrorCode}", 
                payment.Id, error.Item1);
            
            return new PaymentResponseDto
            {
                TransactionId = payment.Id,
                Success = false,
                Status = "Failed",
                Message = "Payment processing failed",
                ProcessedAt = payment.ProcessedAt,
                Amount = payment.Amount,
                ErrorCode = error.Item1,
                ErrorDescription = error.Item2
            };
        }
    }

    public async Task<IEnumerable<PaymentHistoryDto>> GetPaymentHistoryAsync(string userId)
    {
        var payments = await _paymentRepository.GetByUserIdAsync(userId);
        
        return payments.Select(p => new PaymentHistoryDto
        {
            TransactionId = p.Id,
            Amount = p.Amount,
            Currency = p.Currency,
            Status = p.Status,
            ProcessedAt = p.ProcessedAt,
            PaymentMethod = p.PaymentMethod,
            Description = p.Description
        });
    }

    public async Task<PaymentDetailsDto?> GetPaymentDetailsAsync(Guid transactionId, string userId)
    {
        var payment = await _paymentRepository.GetByIdAsync(transactionId);
        
        if (payment == null || payment.UserId != userId)
        {
            return null;
        }

        return new PaymentDetailsDto
        {
            TransactionId = payment.Id,
            Amount = payment.Amount,
            Currency = payment.Currency,
            Status = payment.Status,
            ProcessedAt = payment.ProcessedAt,
            PaymentMethod = payment.PaymentMethod,
            Description = payment.Description,
            SubscriptionId = payment.SubscriptionId,
            InvoiceId = payment.InvoiceId,
            RefundInfo = payment.RefundedAt.HasValue ? new RefundInfo
            {
                RefundedAmount = payment.RefundedAmount ?? 0,
                RefundedAt = payment.RefundedAt.Value,
                RefundReason = payment.RefundReason ?? string.Empty
            } : null
        };
    }

    public async Task<RefundResponseDto> ProcessRefundAsync(Guid transactionId, string userId, RefundRequestDto request)
    {
        var payment = await _paymentRepository.GetByIdAsync(transactionId);
        
        if (payment == null || payment.UserId != userId)
        {
            return new RefundResponseDto
            {
                Success = false,
                Message = "Payment not found"
            };
        }

        if (payment.Status != "Success")
        {
            return new RefundResponseDto
            {
                Success = false,
                Message = "Cannot refund a failed payment"
            };
        }

        if (payment.RefundedAt.HasValue)
        {
            return new RefundResponseDto
            {
                Success = false,
                Message = "Payment already refunded"
            };
        }

        if (request.Amount > payment.Amount)
        {
            return new RefundResponseDto
            {
                Success = false,
                Message = "Refund amount cannot exceed payment amount"
            };
        }

        // Simula processamento de reembolso (95% de sucesso)
        var isSuccess = _random.NextDouble() < 0.95;
        
        if (isSuccess)
        {
            payment.RefundedAt = DateTime.UtcNow;
            payment.RefundedAmount = request.Amount;
            payment.RefundReason = request.Reason;
            payment.Status = request.Amount == payment.Amount ? "Refunded" : "PartiallyRefunded";
            
            await _paymentRepository.UpdateAsync(payment);
            
            _logger.LogInformation("Refund processed successfully. TransactionId: {TransactionId}, Amount: {Amount}", 
                transactionId, request.Amount);
            
            return new RefundResponseDto
            {
                Success = true,
                Message = "Refund processed successfully",
                RefundedAmount = request.Amount,
                RefundedAt = payment.RefundedAt.Value
            };
        }
        else
        {
            _logger.LogWarning("Refund failed. TransactionId: {TransactionId}", transactionId);
            
            return new RefundResponseDto
            {
                Success = false,
                Message = "Failed to process refund. Please try again later."
            };
        }
    }
}
