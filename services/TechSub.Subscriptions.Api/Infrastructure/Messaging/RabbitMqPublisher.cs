using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using TechSub.Shared.Constants;
using TechSub.Shared.Events;

namespace TechSub.Subscriptions.Api.Infrastructure.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message) where T : class;
}

public class RabbitMqPublisher : IMessagePublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(IConfiguration configuration, ILogger<RabbitMqPublisher> logger)
    {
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
            
            // Declare exchange
            _channel.ExchangeDeclare(
                exchange: RabbitMqConstants.Exchange,
                type: RabbitMqConstants.ExchangeType,
                durable: true,
                autoDelete: false);
            
            _logger.LogInformation("RabbitMQ connection established for Subscriptions API");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to RabbitMQ");
            throw;
        }
    }

    public async Task PublishAsync<T>(T message) where T : class
    {
        try
        {
            var routingKey = GetRoutingKey(message);
            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = _channel.CreateBasicProperties();
            properties.ContentType = "application/json";
            properties.DeliveryMode = 2; // Persistent
            properties.MessageId = Guid.NewGuid().ToString();
            properties.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            _channel.BasicPublish(
                exchange: RabbitMqConstants.Exchange,
                routingKey: routingKey,
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Published message to {RoutingKey}: {MessageType}", 
                routingKey, message.GetType().Name);
            
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish message");
            throw;
        }
    }

    private string GetRoutingKey<T>(T message) where T : class
    {
        return message switch
        {
            SubscriptionCreatedEvent => RabbitMqConstants.RoutingKeys.SubscriptionCreated,
            SubscriptionStatusChangedEvent => RabbitMqConstants.RoutingKeys.SubscriptionStatusChanged,
            SubscriptionCanceledEvent => RabbitMqConstants.RoutingKeys.SubscriptionCanceled,
            _ => "unknown.event"
        };
    }

    public void Dispose()
    {
        _channel?.Close();
        _channel?.Dispose();
        _connection?.Close();
        _connection?.Dispose();
    }
}
