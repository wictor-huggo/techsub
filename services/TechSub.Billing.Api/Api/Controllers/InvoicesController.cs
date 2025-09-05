using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TechSub.Billing.Api.Application.DTOs;
using TechSub.Billing.Api.Application.Interfaces;

namespace TechSub.Billing.Api.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoiceService;
    private readonly ILogger<InvoicesController> _logger;

    public InvoicesController(
        IInvoiceService invoiceService,
        ILogger<InvoicesController> logger)
    {
        _invoiceService = invoiceService;
        _logger = logger;
    }

    /// <summary>
    /// Lista faturas do usuário
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<InvoiceDto>>> GetInvoices(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var invoices = await _invoiceService.GetUserInvoicesAsync(userId, pageNumber, pageSize);
        return Ok(invoices);
    }

    /// <summary>
    /// Busca detalhes de uma fatura específica
    /// </summary>
    [HttpGet("{invoiceId}")]
    public async Task<ActionResult<InvoiceDetailsDto>> GetInvoiceDetails(Guid invoiceId)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var invoice = await _invoiceService.GetInvoiceDetailsAsync(invoiceId, userId);
        
        if (invoice == null)
        {
            return NotFound();
        }

        return Ok(invoice);
    }

    /// <summary>
    /// Gera uma nova fatura
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<InvoiceDto>> GenerateInvoice([FromBody] GenerateInvoiceDto request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        request.UserId = userId;
        var invoice = await _invoiceService.GenerateInvoiceAsync(request);
        
        return CreatedAtAction(
            nameof(GetInvoiceDetails), 
            new { invoiceId = invoice.Id }, 
            invoice);
    }

    /// <summary>
    /// Baixa PDF de uma fatura
    /// </summary>
    [HttpGet("{invoiceId}/pdf")]
    public async Task<IActionResult> DownloadInvoicePdf(Guid invoiceId)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var pdfBytes = await _invoiceService.GetInvoicePdfAsync(invoiceId, userId);
        
        if (pdfBytes == null)
        {
            return NotFound();
        }

        return File(pdfBytes, "application/pdf", $"invoice_{invoiceId}.pdf");
    }

    /// <summary>
    /// Marca fatura como paga
    /// </summary>
    [HttpPost("{invoiceId}/mark-paid")]
    public async Task<ActionResult<InvoiceDto>> MarkInvoiceAsPaid(
        Guid invoiceId,
        [FromBody] MarkInvoicePaidDto request)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var invoice = await _invoiceService.MarkInvoiceAsPaidAsync(invoiceId, userId, request);
        
        if (invoice == null)
        {
            return NotFound();
        }

        return Ok(invoice);
    }
}
