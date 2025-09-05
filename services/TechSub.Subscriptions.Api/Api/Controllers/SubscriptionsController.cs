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
[Route("api/subscriptions")]
[Authorize]
[Produces("application/json")]
public class SubscriptionsController : ControllerBase
{
    private readonly ISubscriptionService _subscriptionService;
    private readonly ILogger<SubscriptionsController> _logger;

    public SubscriptionsController(ISubscriptionService subscriptionService, ILogger<SubscriptionsController> logger)
    {
        _subscriptionService = subscriptionService;
        _logger = logger;
    }

    /// <summary>
    /// Create new subscription for authenticated user
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateSubscription([FromBody] CreateSubscriptionRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new ErrorResponse
                {
                    Message = "Invalid user token",
                    Code = "UNAUTHORIZED",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            // Parse and validate request
            if (!Guid.TryParse(request.PlanId, out var planId))
            {
                return BadRequest(new ErrorResponse
                {
                    Message = "Invalid plan ID format",
                    Code = "VALIDATION_ERROR",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            if (!Enum.TryParse<BillingCycle>(request.BillingCycle, out var billingCycle))
            {
                return BadRequest(new ErrorResponse
                {
                    Message = "Invalid billing cycle. Must be 'Monthly' or 'Annual'",
                    Code = "VALIDATION_ERROR",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var dto = new CreateSubscriptionDto
            {
                PlanId = planId,
                BillingCycle = billingCycle
            };

            var subscription = await _subscriptionService.CreateSubscriptionAsync(userId, dto);
            var response = ApiResponse<SubscriptionDto>.Ok(subscription, "Subscription created successfully");
            
            return CreatedAtAction(nameof(GetActiveSubscription), response);
        }
        catch (ConflictException ex)
        {
            return Conflict(new ErrorResponse
            {
                Message = ex.Message,
                Code = "CONFLICT",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse
            {
                Message = ex.Message,
                Code = "NOT_FOUND",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new ErrorResponse
            {
                Message = ex.Message,
                Code = "BUSINESS_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating subscription for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while creating subscription",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Get current user's active subscription
    /// </summary>
    [HttpGet("active")]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetActiveSubscription()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new ErrorResponse
                {
                    Message = "Invalid user token",
                    Code = "UNAUTHORIZED",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var subscription = await _subscriptionService.GetUserActiveSubscriptionAsync(userId);
            if (subscription == null)
            {
                return NotFound(new ErrorResponse
                {
                    Message = "No active subscription found",
                    Code = "NOT_FOUND",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var response = ApiResponse<SubscriptionDto>.Ok(subscription);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active subscription for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while retrieving subscription",
                Code = "INTERNAL_ERROR", 
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Get all user subscriptions (history)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<SubscriptionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetUserSubscriptions()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new ErrorResponse
                {
                    Message = "Invalid user token",
                    Code = "UNAUTHORIZED",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var subscriptions = await _subscriptionService.GetUserSubscriptionsAsync(userId);
            var response = ApiResponse<List<SubscriptionDto>>.Ok(subscriptions);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting subscriptions for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while retrieving subscriptions",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Change current subscription plan
    /// </summary>
    [HttpPut("change-plan")]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePlan([FromBody] ChangePlanDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new ErrorResponse
                {
                    Message = "Invalid user token",
                    Code = "UNAUTHORIZED",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var subscription = await _subscriptionService.ChangePlanAsync(userId, dto);
            var response = ApiResponse<SubscriptionDto>.Ok(subscription, "Plan changed successfully");
            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse
            {
                Message = ex.Message,
                Code = "NOT_FOUND",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing plan for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while changing plan",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Cancel current subscription
    /// </summary>
    [HttpPost("cancel")]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CancelSubscription()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new ErrorResponse
                {
                    Message = "Invalid user token",
                    Code = "UNAUTHORIZED",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var subscription = await _subscriptionService.CancelSubscriptionAsync(userId);
            var response = ApiResponse<SubscriptionDto>.Ok(subscription, "Subscription cancelled successfully");
            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse
            {
                Message = ex.Message,
                Code = "NOT_FOUND",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling subscription for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while cancelling subscription",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Add payment method to subscription
    /// </summary>
    [HttpPost("payment-method")]
    [ProducesResponseType(typeof(ApiResponse<SubscriptionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddPaymentMethod([FromBody] AddPaymentMethodDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized(new ErrorResponse
                {
                    Message = "Invalid user token",
                    Code = "UNAUTHORIZED",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var subscription = await _subscriptionService.AddPaymentMethodAsync(userId, dto);
            var response = ApiResponse<SubscriptionDto>.Ok(subscription, "Payment method added successfully");
            return Ok(response);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new ErrorResponse
            {
                Message = ex.Message,
                Code = "NOT_FOUND",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding payment method for user: {UserId}", GetCurrentUserId());
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while adding payment method",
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
