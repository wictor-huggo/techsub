using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using TechSub.Identity.Api.Domain.Entities;
using TechSub.Identity.Api.Infrastructure.Services;

namespace TechSub.Tests.Unit.Identity;

public class JwtServiceTests
{
    private readonly JwtService _jwtService;
    private readonly IConfiguration _configuration;
    private readonly Mock<ILogger<JwtService>> _loggerMock;

    public JwtServiceTests()
    {
        var configData = new Dictionary<string, string>
        {
            ["Jwt:SigningKey"] = "this-is-a-very-long-test-signing-key-for-jwt-tokens-replace-in-production",
            ["Jwt:Issuer"] = "techsub-test",
            ["Jwt:Audience"] = "techsub-api-test",
            ["Jwt:ExpirationInMinutes"] = "60",
            ["Jwt:RefreshExpirationInDays"] = "7"
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData!)
            .Build();

        _loggerMock = new Mock<ILogger<JwtService>>();
        _jwtService = new JwtService(_configuration, _loggerMock.Object);
    }

    [Fact]
    public void GenerateAccessToken_WithValidUser_ShouldReturnToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "test@example.com";

        // Act
        var token = _jwtService.GenerateAccessToken(userId, email);

        // Assert
        token.Should().NotBeNullOrEmpty();
        
        // Verify token structure
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);
        jwt.Should().NotBeNull();
    }

    [Fact]
    public void GenerateAccessToken_ShouldIncludeCorrectClaims()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "test@example.com";

        // Act
        var token = _jwtService.GenerateAccessToken(userId, email);
        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);

        // Assert
        jwt.Claims.Should().Contain(c => c.Type == "sub" && c.Value == userId.ToString());
        jwt.Claims.Should().Contain(c => c.Type == "id" && c.Value == userId.ToString());
        jwt.Claims.Should().Contain(c => c.Type == "email" && c.Value == email);
        jwt.Claims.Should().Contain(c => c.Type == "jti");
        jwt.Claims.Should().Contain(c => c.Type == "iat");
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnBase64String()
    {
        // Act
        var refreshToken = _jwtService.GenerateRefreshToken();

        // Assert
        refreshToken.Should().NotBeNullOrEmpty();
        // Verify it's a valid base64 string
        var bytes = Convert.FromBase64String(refreshToken);
        bytes.Length.Should().Be(32);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnUniqueTokens()
    {
        // Act
        var token1 = _jwtService.GenerateRefreshToken();
        var token2 = _jwtService.GenerateRefreshToken();

        // Assert
        token1.Should().NotBe(token2);
    }

    [Fact]
    public void ValidateToken_WithValidToken_ShouldReturnTrue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "test@example.com";
        var token = _jwtService.GenerateAccessToken(userId, email);

        // Act
        var isValid = _jwtService.ValidateToken(token);

        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void ValidateToken_WithInvalidToken_ShouldReturnFalse()
    {
        // Arrange
        var invalidToken = "invalid.jwt.token";

        // Act
        var isValid = _jwtService.ValidateToken(invalidToken);

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ValidateToken_WithExpiredToken_ShouldReturnFalse()
    {
        // Arrange - Create a JWT service with very short expiration
        var configData = new Dictionary<string, string>
        {
            ["Jwt:SigningKey"] = "this-is-a-very-long-test-signing-key-for-jwt-tokens-replace-in-production",
            ["Jwt:Issuer"] = "techsub-test",
            ["Jwt:Audience"] = "techsub-api-test"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData!)
            .Build();

        // Create an expired token manually
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configData["Jwt:SigningKey"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "techsub-test",
            audience: "techsub-api-test",
            claims: new[] { new Claim("sub", Guid.NewGuid().ToString()) },
            expires: DateTime.UtcNow.AddMinutes(-1), // Already expired
            signingCredentials: credentials
        );

        var expiredToken = new JwtSecurityTokenHandler().WriteToken(token);

        // Act
        var isValid = _jwtService.ValidateToken(expiredToken);

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void GetUserIdFromToken_WithValidToken_ShouldReturnUserId()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "test@example.com";
        var token = _jwtService.GenerateAccessToken(userId, email);

        // Act
        var extractedUserId = _jwtService.GetUserIdFromToken(token);

        // Assert
        extractedUserId.Should().NotBeNull();
        extractedUserId.Should().Be(userId);
    }

    [Fact]
    public void GetUserIdFromToken_WithInvalidToken_ShouldReturnNull()
    {
        // Arrange
        var invalidToken = "invalid.jwt.token";

        // Act
        var userId = _jwtService.GetUserIdFromToken(invalidToken);

        // Assert
        userId.Should().BeNull();
    }

    [Fact]
    public void GetUserIdFromToken_WithTokenMissingUserId_ShouldReturnNull()
    {
        // Arrange - Create token without user ID claim
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            "this-is-a-very-long-test-signing-key-for-jwt-tokens-replace-in-production"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "techsub-test",
            audience: "techsub-api-test",
            claims: new[] { new Claim("email", "test@example.com") }, // No sub claim
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        // Act
        var userId = _jwtService.GetUserIdFromToken(tokenString);

        // Assert
        userId.Should().BeNull();
    }
}
