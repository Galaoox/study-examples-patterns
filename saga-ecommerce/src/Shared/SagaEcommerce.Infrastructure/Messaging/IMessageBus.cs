using SagaEcommerce.Shared.Messages;

namespace SagaEcommerce.Infrastructure.Messaging;

public interface IMessageBus
{
    Task PublishAsync<T>(T message, string routingKey, CancellationToken cancellationToken = default)
        where T : IMessage;
}
