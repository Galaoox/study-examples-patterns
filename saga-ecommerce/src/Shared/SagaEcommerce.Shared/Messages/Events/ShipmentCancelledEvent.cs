namespace SagaEcommerce.Shared.Messages.Events;

public sealed record ShipmentCancelledEvent : MessageBase
{
    public override string MessageType => nameof(ShipmentCancelledEvent);
    public Guid OrderId { get; init; }
    public Guid ShipmentId { get; init; }
}
