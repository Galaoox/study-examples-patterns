namespace SagaEcommerce.Shared.Messages;

public interface IMessage
{
    Guid MessageId { get; }
    Guid SagaId { get; }
    Guid CorrelationId { get; }
    string MessageType { get; }
    DateTime OccurredAt { get; }
}
