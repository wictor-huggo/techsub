using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using TechSub.Billing.Api.Application.Interfaces;
using TechSub.Billing.Api.Application.Services;
using TechSub.Shared.Constants;
using TechSub.Shared.Events;

namespace TechSub.Billing.Api.Infrastructure.Messaging;

public class SubscriptionEventConsumer : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SubscriptionEventConsumer> _logger;
    private IConnection _connection;
    private IModel _channel;

    public SubscriptionEventConsumer(
        IServiceProvider serviceProvider, 
        ILogger<SubscriptionEventConsumer> logger,
        IConfiguration configuration)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:Host"] ?? "localhost",
            UserName = configuration["RabbitMq:Username"] ?? "techsub",
            Password = configuration["RabbitMq:Password"] ?? "techsub123",
            VirtualHost = configuration["RabbitMq:VirtualHost"] ?? "techsub",
            DispatchConsumersAsync = true
        };

        try
        {
            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();
            
            // Declare exchange and queue
            _channel.ExchangeDeclare(RabbitMqConstants.Exchange, RabbitMqConstants.ExchangeType, true);
            _channel.QueueDeclare(RabbitMqConstants.Queues.Billing, true, false, false);
            
            // Bind queue to exchange with routing keys
            _channel.QueueBind(RabbitMqConstants.Queues.Billing, RabbitMqConstants.Exchange, 
                RabbitMqConstants.RoutingKeys.SubscriptionCreated);
            _channel.QueueBind(RabbitMqConstants.Queues.Billing, RabbitMqConstants.Exchange, 
                RabbitMqConstants.RoutingKeys.SubscriptionCanceled);
            _channel.QueueBind(RabbitMqConstants.Queues.Billing, RabbitMqConstants.Exchange, 
                RabbitMqConstants.RoutingKeys.SubscriptionStatusChanged);
                
            _logger.LogInformation("RabbitMQ consumer configured for Billing API");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to configure RabbitMQ consumer");
            throw;
        }
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += OnMessageReceived;

        _channel.BasicConsume(RabbitMqConstants.Queues.Billing, false, consumer);
        _logger.LogInformation("Started consuming subscription events");

        return Task.CompletedTask;
    }

    private async Task OnMessageReceived(object sender, BasicDeliverEventArgs e)
    {
        var body = e.Body.ToArray();
        var message = Encoding.UTF8.GetString(body);

        try
        {
            _logger.LogInformation("Received message with routing key: {RoutingKey}", e.RoutingKey);

            using var scope = _serviceProvider.CreateScope();

            if (e.RoutingKey == RabbitMqConstants.RoutingKeys.SubscriptionCreated)
            {
                await HandleSubscriptionCreated(message, scope);
            }
            else if (e.RoutingKey == RabbitMqConstants.RoutingKeys.SubscriptionCanceled)
            {
                await HandleSubscriptionCanceled(message, scope);
            }
            else if (e.RoutingKey == RabbitMqConstants.RoutingKeys.SubscriptionStatusChanged)
            {
                await HandleSubscriptionStatusChanged(message, scope);
            }

            _channel.BasicAck(e.DeliveryTag, false);
            _logger.LogInformation("Message processed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message: {Message}", message);
            _channel.BasicNack(e.DeliveryTag, false, false); // Send to dead letter
        }
    }

    private async Task HandleSubscriptionCreated(string message, IServiceScope scope)
    {
        var subscriptionEvent = JsonSerializer.Deserialize<SubscriptionCreatedEvent>(message);
        if (subscriptionEvent == null) return;

        _logger.LogInformation("Processing subscription created: {SubscriptionId}", subscriptionEvent.SubscriptionId);

        // If no trial or trial already expired, generate invoice immediately
        if (subscriptionEvent.TrialEndsAt == null || subscriptionEvent.TrialEndsAt <= DateTime.UtcNow)
        {
            var enhancedInvoiceService = scope.ServiceProvider.GetRequiredService<EnhancedInvoiceService>();
            
            // For immediate billing, create invoice
            var periodStart = DateTime.UtcNow;
            var periodEnd = subscriptionEvent.Cycle == "Monthly" ? periodStart.AddMonths(1) : periodStart.AddYears(1);
            
            await enhancedInvoiceService.CreateSubscriptionInvoiceAsync(
                subscriptionEvent.SubscriptionId,
                subscriptionEvent.UserId,
                99.99m, // Would ideally come from plan info in event
                "Pro Plan", // Would ideally come from plan info in event
                periodStart,
                periodEnd
            );
            
            _logger.LogInformation("Invoice auto-generated for immediate subscription: {SubscriptionId}", 
                subscriptionEvent.SubscriptionId);
        }
        else
        {
            _logger.LogInformation("Subscription {SubscriptionId} is in trial until {TrialEnd} - no immediate invoice", 
                subscriptionEvent.SubscriptionId, subscriptionEvent.TrialEndsAt);
        }
    }

    private async Task HandleSubscriptionCanceled(string message, IServiceScope scope)
    {
        var cancelEvent = JsonSerializer.Deserialize<SubscriptionCanceledEvent>(message);
        if (cancelEvent == null) return;

        _logger.LogInformation("Processing subscription canceled: {SubscriptionId}", cancelEvent.SubscriptionId);
        
        // Handle any pending invoices or refunds
        var invoiceService = scope.ServiceProvider.GetRequiredService<IInvoiceService>();
        // Implementation would go here
    }

    private async Task HandleSubscriptionStatusChanged(string message, IServiceScope scope)
    {
        var statusEvent = JsonSerializer.Deserialize<SubscriptionStatusChangedEvent>(message);
        if (statusEvent == null) return;

        _logger.LogInformation("Processing subscription status change: {SubscriptionId} from {OldStatus} to {NewStatus}", 
            statusEvent.SubscriptionId, statusEvent.OldStatus, statusEvent.NewStatus);

        // If trial expired and converted to paid subscription, generate invoice and process payment
        if (statusEvent.OldStatus == "Trial" && statusEvent.NewStatus == "Active" && 
            statusEvent.Reason?.Contains("Trial expired - converted to paid") == true)
        {
            var enhancedInvoiceService = scope.ServiceProvider.GetRequiredService<EnhancedInvoiceService>();
            var paymentService = scope.ServiceProvider.GetRequiredService<IPaymentService>();

            // Generate invoice for the new billing period
            var periodStart = DateTime.UtcNow;
            var periodEnd = periodStart.AddMonths(1); // Assume monthly for trial conversion
            
            var invoice = await enhancedInvoiceService.CreateSubscriptionInvoiceAsync(
                statusEvent.SubscriptionId,
                Guid.Empty, // Would need UserId in event
                49.90m, // Would ideally come from subscription info
                "Pro Plan",
                periodStart,
                periodEnd
            );
            
            _logger.LogInformation("Auto-generated invoice for trial conversion: {InvoiceId} for subscription: {SubscriptionId}", 
                invoice.Id, statusEvent.SubscriptionId);

            // TODO: Auto-process payment here if payment method exists
            // This would require integration with payment service
        }
    }

    public override void Dispose()
    {
        _channel?.Close();
        _channel?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
        base.Dispose();
    }
}
