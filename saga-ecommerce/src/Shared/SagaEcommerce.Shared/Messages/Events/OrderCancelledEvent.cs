namespace SagaEcommerce.Shared.Messages.Events;

public sealed record OrderCancelledEvent : MessageBase
{
    public override string MessageType => nameof(OrderCancelledEvent);
    public Guid OrderId { get; init; }
}
