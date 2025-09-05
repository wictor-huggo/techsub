namespace TechSub.Identity.Api.Infrastructure.Messaging;

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message) where T : class;
}
