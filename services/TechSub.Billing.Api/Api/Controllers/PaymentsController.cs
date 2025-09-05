using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TechSub.Billing.Api.Application.DTOs;
using TechSub.Billing.Api.Application.Interfaces;

namespace TechSub.Billing.Api.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        IPaymentService paymentService,
        ILogger<PaymentsController> logger)
    {
        _paymentService = paymentService;
        _logger = logger;
    }

    /// <summary>
    /// Processa um pagamento (simula processamento com 90% de sucesso)
    /// </summary>
    [HttpPost("charge")]
    public async Task<ActionResult<PaymentResponseDto>> ProcessPayment(
        [FromBody] ProcessPaymentDto request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        _logger.LogInformation("Processing payment for user {UserId}, amount: {Amount}", 
            userId, request.Amount);

        var result = await _paymentService.ProcessPaymentAsync(request);
        
        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }

    /// <summary>
    /// Busca histórico de pagamentos do usuário
    /// </summary>
    [HttpGet("history")]
    public async Task<ActionResult<IEnumerable<PaymentHistoryDto>>> GetPaymentHistory()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var history = await _paymentService.GetPaymentHistoryAsync(userId);
        return Ok(history);
    }

    /// <summary>
    /// Busca detalhes de um pagamento específico
    /// </summary>
    [HttpGet("{transactionId}")]
    public async Task<ActionResult<PaymentDetailsDto>> GetPaymentDetails(Guid transactionId)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var payment = await _paymentService.GetPaymentDetailsAsync(transactionId, userId);
        
        if (payment == null)
        {
            return NotFound();
        }

        return Ok(payment);
    }

    /// <summary>
    /// Processa reembolso de um pagamento
    /// </summary>
    [HttpPost("{transactionId}/refund")]
    public async Task<ActionResult<RefundResponseDto>> ProcessRefund(
        Guid transactionId,
        [FromBody] RefundRequestDto request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _paymentService.ProcessRefundAsync(transactionId, userId, request);
        
        if (result.Success)
        {
            return Ok(result);
        }

        return BadRequest(result);
    }
}
