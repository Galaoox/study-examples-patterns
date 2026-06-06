namespace SagaEcommerce.Shared.Messages;

public abstract record MessageBase : IMessage
{
    public Guid MessageId { get; init; } = Guid.NewGuid();
    public Guid SagaId { get; init; }
    public Guid CorrelationId { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public abstract string MessageType { get; }
}
