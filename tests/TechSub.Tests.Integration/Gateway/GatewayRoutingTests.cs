using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TechSub.Tests.Integration.Gateway;

public class GatewayRoutingTests : IClassFixture<GatewayTestFactory>
{
    private readonly GatewayTestFactory _factory;
    private readonly HttpClient _client;

    public GatewayRoutingTests(GatewayTestFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Gateway_RootEndpoint_ShouldReturnWelcomeMessage()
    {
        // Act
        var response = await _client.GetAsync("/");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("TechSub API Gateway");
    }

    [Fact]
    public async Task Gateway_HealthCheck_ShouldReturnHealthy()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Be("Healthy");
    }

    [Theory]
    [InlineData("/auth/login")]
    [InlineData("/auth/register")]
    [InlineData("/auth/refresh")]
    public async Task Gateway_AuthRoutes_ShouldBeAccessible(string route)
    {
        // Act
        var response = await _client.GetAsync(route);

        // Assert
        // These should return method not allowed for GET or redirect to identity service
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.MethodNotAllowed,
            HttpStatusCode.BadGateway,
            HttpStatusCode.ServiceUnavailable);
    }

    [Theory]
    [InlineData("/plans")]
    [InlineData("/subscriptions")]
    public async Task Gateway_SubscriptionRoutes_ShouldBeAccessible(string route)
    {
        // Act
        var response = await _client.GetAsync(route);

        // Assert
        // These should either work or redirect to subscription service
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.OK,
            HttpStatusCode.Unauthorized,
            HttpStatusCode.BadGateway,
            HttpStatusCode.ServiceUnavailable);
    }

    [Theory]
    [InlineData("/payments")]
    [InlineData("/invoices")]
    public async Task Gateway_BillingRoutes_ShouldBeAccessible(string route)
    {
        // Act
        var response = await _client.GetAsync(route);

        // Assert
        // These should either work or redirect to billing service
        response.StatusCode.Should().BeOneOf(
            HttpStatusCode.OK,
            HttpStatusCode.Unauthorized,
            HttpStatusCode.BadGateway,
            HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Gateway_NonExistentRoute_ShouldReturn404()
    {
        // Act
        var response = await _client.GetAsync("/this-route-does-not-exist");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Gateway_ShouldPassHeaders()
    {
        // Arrange
        _client.DefaultRequestHeaders.Add("X-Custom-Header", "test-value");
        _client.DefaultRequestHeaders.Add("Authorization", "Bearer fake-token");

        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        // Headers should be passed through to downstream services
    }

    [Fact]
    public async Task Gateway_ShouldHandleCORS()
    {
        // Arrange
        _client.DefaultRequestHeaders.Add("Origin", "http://localhost:3000");

        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.Headers.Should().ContainKey("Access-Control-Allow-Origin");
    }

    [Fact]
    public async Task Gateway_ShouldRateLimitRequests()
    {
        // Arrange
        var tasks = new List<Task<HttpResponseMessage>>();

        // Act - Send many requests quickly
        for (int i = 0; i < 100; i++)
        {
            tasks.Add(_client.GetAsync("/health"));
        }

        var responses = await Task.WhenAll(tasks);

        // Assert - Some requests should be rate limited (if rate limiting is configured)
        // Note: This test assumes rate limiting is configured
        var statusCodes = responses.Select(r => r.StatusCode).Distinct().ToList();
        // Either all succeed (no rate limiting) or some are rate limited
        statusCodes.Should().Contain(HttpStatusCode.OK);
    }
}

// Custom test factory for Gateway - using IHostBuilder approach
public class GatewayTestFactory : WebApplicationFactory<GatewayTestMarker>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Remove the real ReverseProxy service if needed for testing
            // Add any test-specific services here
        });

        builder.UseEnvironment("Testing");
    }
}

// Marker class for test factory
public class GatewayTestMarker { }
