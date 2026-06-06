namespace SagaEcommerce.Shared.Messages.Events;

public sealed record OrderCreatedEvent : MessageBase
{
    public override string MessageType => nameof(OrderCreatedEvent);
    public Guid OrderId { get; init; }
    public decimal TotalAmount { get; init; }
}
