namespace SagaEcommerce.Shared.Messages.Events;

public sealed record ShipmentArrangedEvent : MessageBase
{
    public override string MessageType => nameof(ShipmentArrangedEvent);
    public Guid OrderId { get; init; }
    public Guid ShipmentId { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
}
