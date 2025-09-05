using TechSub.Identity.Api.Application.DTOs;
using TechSub.Identity.Api.Application.Interfaces;
using TechSub.Identity.Api.Domain.Entities;
using TechSub.Identity.Api.Infrastructure.Data.Repositories;
using TechSub.Identity.Api.Infrastructure.Messaging;
using TechSub.Shared.Events;
using TechSub.Shared.Exceptions;

namespace TechSub.Identity.Api.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtService _jwtService;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtService jwtService,
        IMessagePublisher messagePublisher,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtService = jwtService;
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public async Task<UserDto> RegisterAsync(RegisterDto dto)
    {
        // Check if user exists
        var existingUser = await _userRepository.GetByEmailAsync(dto.Email);
        if (existingUser != null)
        {
            throw new ConflictException("User with this email already exists");
        }

        // Hash password
        var passwordHash = _passwordHasher.HashPassword(dto.Password);

        // Create user
        var user = new User(dto.Email, passwordHash);
        await _userRepository.AddAsync(user);

        // Publish event
        await _messagePublisher.PublishAsync(new UserRegisteredEvent
        {
            UserId = user.Id,
            Email = user.Email,
            RegisteredAt = user.CreatedAt
        });

        _logger.LogInformation("User registered successfully: {Email}", dto.Email);

        return new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<TokenResponseDto> LoginAsync(LoginDto dto)
    {
        // Find user
        var user = await _userRepository.GetByEmailAsync(dto.Email);
        if (user == null)
        {
            throw new UnauthorizedException("Invalid email or password");
        }

        // Verify password
        if (!_passwordHasher.VerifyPassword(dto.Password, user.PasswordHash))
        {
            throw new UnauthorizedException("Invalid email or password");
        }

        // Generate tokens
        var accessToken = _jwtService.GenerateAccessToken(user.Id, user.Email);
        var refreshToken = _jwtService.GenerateRefreshToken();

        // Save refresh token
        user.SetRefreshToken(refreshToken, DateTime.UtcNow.AddDays(7));
        await _userRepository.UpdateAsync(user);

        _logger.LogInformation("User logged in successfully: {Email}", dto.Email);

        return new TokenResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = 3600
        };
    }

    public async Task<TokenResponseDto> RefreshTokenAsync(RefreshTokenDto dto)
    {
        // Find user by refresh token
        var user = await _userRepository.GetByRefreshTokenAsync(dto.RefreshToken);
        if (user == null || !user.IsRefreshTokenValid())
        {
            throw new UnauthorizedException("Invalid or expired refresh token");
        }

        // Generate new tokens
        var accessToken = _jwtService.GenerateAccessToken(user.Id, user.Email);
        var refreshToken = _jwtService.GenerateRefreshToken();

        // Update refresh token
        user.SetRefreshToken(refreshToken, DateTime.UtcNow.AddDays(7));
        await _userRepository.UpdateAsync(user);

        _logger.LogInformation("Token refreshed for user: {Email}", user.Email);

        return new TokenResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = 3600
        };
    }

    public async Task<UserDto> GetUserByIdAsync(Guid userId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            throw new NotFoundException("User not found");
        }

        return new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            CreatedAt = user.CreatedAt
        };
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            throw new NotFoundException("User not found");
        }

        // Verify current password
        if (!_passwordHasher.VerifyPassword(dto.CurrentPassword, user.PasswordHash))
        {
            throw new UnauthorizedException("Current password is incorrect");
        }

        // Update password
        var newPasswordHash = _passwordHasher.HashPassword(dto.NewPassword);
        user.UpdatePassword(newPasswordHash);
        await _userRepository.UpdateAsync(user);

        _logger.LogInformation("Password changed for user: {UserId}", userId);

        return true;
    }

    public async Task<bool> ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await _userRepository.GetByEmailAsync(dto.Email);
        if (user == null)
        {
            // Don't reveal if user exists
            return true;
        }

        // TODO: Generate reset token and send email
        _logger.LogInformation("Password reset requested for: {Email}", dto.Email);

        return true;
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordDto dto)
    {
        // TODO: Validate reset token
        // TODO: Update password

        _logger.LogInformation("Password reset completed");

        return true;
    }
}
