using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TechSub.Subscriptions.Api.Application.DTOs;
using TechSub.Subscriptions.Api.Application.Interfaces;
using TechSub.Shared.DTOs;
using TechSub.Shared.Domain;
using TechSub.Shared.Exceptions;

namespace TechSub.Subscriptions.Api.Api.Controllers;

[ApiController]
[Route("api/plans")]
[Produces("application/json")]
public class PlansController : ControllerBase
{
    private readonly IPlanService _planService;
    private readonly ILogger<PlansController> _logger;

    public PlansController(IPlanService planService, ILogger<PlansController> logger)
    {
        _planService = planService;
        _logger = logger;
    }

    /// <summary>
    /// Get all active subscription plans
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<PlanDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActivePlans()
    {
        var plans = await _planService.GetActivePlansAsync();
        var response = ApiResponse<List<PlanDto>>.Ok(plans, "Plans retrieved successfully");
        return Ok(response);
    }

    /// <summary>
    /// Get plan by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PlanDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPlan(Guid id)
    {
        var plan = await _planService.GetPlanByIdAsync(id);
        if (plan == null)
        {
            return NotFound(new ErrorResponse
            {
                Message = "Plan not found",
                Code = "NOT_FOUND",
                RequestId = HttpContext.TraceIdentifier
            });
        }

        var response = ApiResponse<PlanDto>.Ok(plan);
        return Ok(response);
    }

    /// <summary>
    /// Create new plan (Admin only)
    /// </summary>
    [HttpPost]
    [Authorize] // In production, this should be admin-only
    [ProducesResponseType(typeof(ApiResponse<PlanDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreatePlan([FromBody] CreatePlanDto dto)
    {
        try
        {
            var plan = await _planService.CreatePlanAsync(dto);
            var response = ApiResponse<PlanDto>.Ok(plan, "Plan created successfully");
            return CreatedAtAction(nameof(GetPlan), new { id = plan.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating plan");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while creating the plan",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }
}
