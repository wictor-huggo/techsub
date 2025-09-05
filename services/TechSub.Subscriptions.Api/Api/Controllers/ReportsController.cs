using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TechSub.Subscriptions.Api.Application.DTOs;
using TechSub.Subscriptions.Api.Application.Interfaces;
using TechSub.Shared.DTOs;

namespace TechSub.Subscriptions.Api.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
[Produces("application/json")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(IReportService reportService, ILogger<ReportsController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    /// <summary>
    /// Get Monthly Recurring Revenue (MRR) report
    /// </summary>
    [HttpGet("mrr")]
    [ProducesResponseType(typeof(ApiResponse<MrrReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMrrReport()
    {
        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("MRR report requested by user: {UserId}", userId);

            var mrrReport = await _reportService.GetMrrReportAsync();
            var response = ApiResponse<MrrReportDto>.Ok(mrrReport, "MRR report generated successfully");
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating MRR report");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while generating MRR report",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Get subscription analytics report
    /// </summary>
    [HttpGet("subscriptions")]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetSubscriptionReport()
    {
        try
        {
            var userId = GetCurrentUserId();
            _logger.LogInformation("Subscription report requested by user: {UserId}", userId);

            var report = await _reportService.GetSubscriptionReportAsync();
            var response = ApiResponse<SubscriptionReportDto>.Ok(report, "Subscription report generated successfully");
            
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating subscription report");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while generating subscription report",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? 
                         User.FindFirst("sub")?.Value ?? 
                         User.FindFirst("id")?.Value;
        
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }
}
