namespace SagaEcommerce.Shared.Messages.Events;

public sealed record ShipmentFailedEvent : MessageBase
{
    public override string MessageType => nameof(ShipmentFailedEvent);
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
