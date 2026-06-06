using SagaEcommerce.Shared.Messages;

namespace SagaEcommerce.Infrastructure.Messaging;

public interface IMessageHandler<in T> where T : IMessage
{
    Task HandleAsync(T message, CancellationToken cancellationToken = default);
}
