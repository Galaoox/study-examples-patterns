namespace SagaEcommerce.Shared.Messages.Events;

public sealed record OrderCreationFailedEvent : MessageBase
{
    public override string MessageType => nameof(OrderCreationFailedEvent);
    public string Reason { get; init; } = string.Empty;
}
