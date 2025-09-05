using TechSub.Subscriptions.Api.Application.Interfaces;

namespace TechSub.Subscriptions.Api.Infrastructure.BackgroundServices;

/// <summary>
/// Background service responsável pela conversão automática de trials e renovações
/// Monitora o sistema a cada hora e executa:
/// - Processamento de trials expirados às 02:00 UTC
/// - Processamento de cobranças recorrentes às 03:00 UTC
/// </summary>
public class SubscriptionMaintenanceService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SubscriptionMaintenanceService> _logger;
    private readonly TimeSpan _executionInterval = TimeSpan.FromHours(1); // Verifica a cada hora

    public SubscriptionMaintenanceService(
        IServiceProvider serviceProvider, 
        ILogger<SubscriptionMaintenanceService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Subscription Maintenance Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessSubscriptionMaintenance();
                await Task.Delay(_executionInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Subscription Maintenance Service stopped");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Subscription Maintenance Service");
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // Wait 5min on error
            }
        }
    }

    private async Task ProcessSubscriptionMaintenance()
    {
        using var scope = _serviceProvider.CreateScope();
        var subscriptionService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();

        var now = DateTime.UtcNow;

        // Process trial expirations daily at 02:00 UTC
        if (now.Hour == 2 && now.Minute < 5)
        {
            _logger.LogInformation("Processing trial expirations at {Time}", now);
            await subscriptionService.ProcessTrialExpirationAsync();
        }

        // Process recurring billing daily at 03:00 UTC  
        if (now.Hour == 3 && now.Minute < 5)
        {
            _logger.LogInformation("Processing recurring billing at {Time}", now);
            await subscriptionService.ProcessRecurringBillingAsync();
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Subscription Maintenance Service is stopping");
        return base.StopAsync(cancellationToken);
    }
}
