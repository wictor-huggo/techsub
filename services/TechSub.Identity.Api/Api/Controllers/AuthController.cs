using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechSub.Identity.Api.Application.DTOs;
using TechSub.Identity.Api.Application.Interfaces;
using TechSub.Shared.DTOs;
using TechSub.Shared.Exceptions;

namespace TechSub.Identity.Api.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        try
        {
            var user = await _authService.RegisterAsync(dto);
            var response = ApiResponse<UserDto>.Ok(user, "User registered successfully");
            return CreatedAtAction(nameof(GetProfile), new { id = user.Id }, response);
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Registration conflict: {Message}", ex.Message);
            return Conflict(new ErrorResponse
            {
                Message = ex.Message,
                Code = "CONFLICT",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new ErrorResponse
            {
                Message = "Validation failed",
                Code = "VALIDATION_ERROR",
                ValidationErrors = ex.Errors,
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during registration");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred during registration",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Login with email and password
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<TokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        try
        {
            var tokens = await _authService.LoginAsync(dto);
            var response = ApiResponse<TokenResponseDto>.Ok(tokens, "Login successful");
            return Ok(response);
        }
        catch (UnauthorizedException ex)
        {
            _logger.LogWarning("Login failed for email: {Email}", dto.Email);
            return Unauthorized(new ErrorResponse
            {
                Message = ex.Message,
                Code = "UNAUTHORIZED",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred during login",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Refresh access token
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponse<TokenResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenDto dto)
    {
        try
        {
            var tokens = await _authService.RefreshTokenAsync(dto);
            var response = ApiResponse<TokenResponseDto>.Ok(tokens, "Token refreshed successfully");
            return Ok(response);
        }
        catch (UnauthorizedException ex)
        {
            _logger.LogWarning("Token refresh failed");
            return Unauthorized(new ErrorResponse
            {
                Message = ex.Message,
                Code = "UNAUTHORIZED",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during token refresh");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred during token refresh",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Get current user profile
    /// </summary>
    [HttpGet("profile")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile()
    {
        try
        {
            var userIdClaim = User.FindFirst("sub")?.Value ?? User.FindFirst("id")?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new ErrorResponse
                {
                    Message = "Invalid user token",
                    Code = "UNAUTHORIZED",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var user = await _authService.GetUserByIdAsync(userId);
            var response = ApiResponse<UserDto>.Ok(user);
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
            _logger.LogError(ex, "Error getting user profile");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while fetching profile",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Change password
    /// </summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        try
        {
            var userIdClaim = User.FindFirst("sub")?.Value ?? User.FindFirst("id")?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Unauthorized(new ErrorResponse
                {
                    Message = "Invalid user token",
                    Code = "UNAUTHORIZED",
                    RequestId = HttpContext.TraceIdentifier
                });
            }

            var result = await _authService.ChangePasswordAsync(userId, dto);
            var response = ApiResponse<bool>.Ok(result, "Password changed successfully");
            return Ok(response);
        }
        catch (UnauthorizedException ex)
        {
            return Unauthorized(new ErrorResponse
            {
                Message = ex.Message,
                Code = "UNAUTHORIZED",
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new ErrorResponse
            {
                Message = "Validation failed",
                Code = "VALIDATION_ERROR",
                ValidationErrors = ex.Errors,
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while changing password",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Request password reset
    /// </summary>
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        try
        {
            var result = await _authService.ForgotPasswordAsync(dto);
            var response = ApiResponse<bool>.Ok(result, "If the email exists, a reset link has been sent");
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during forgot password");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while processing your request",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    /// <summary>
    /// Reset password with token
    /// </summary>
    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(ApiResponse<bool>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        try
        {
            var result = await _authService.ResetPasswordAsync(dto);
            var response = ApiResponse<bool>.Ok(result, "Password reset successfully");
            return Ok(response);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new ErrorResponse
            {
                Message = "Validation failed",
                Code = "VALIDATION_ERROR",
                ValidationErrors = ex.Errors,
                RequestId = HttpContext.TraceIdentifier
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during password reset");
            return StatusCode(500, new ErrorResponse
            {
                Message = "An error occurred while resetting password",
                Code = "INTERNAL_ERROR",
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }

    // Private helper method for getting user profile by ID
    [HttpGet("profile/{id:guid}")]
    [Authorize]
    [ApiExplorerSettings(IgnoreApi = true)]
    private async Task<IActionResult> GetProfile(Guid id)
    {
        var user = await _authService.GetUserByIdAsync(id);
        return Ok(ApiResponse<UserDto>.Ok(user));
    }
}
