namespace SagaEcommerce.Shared.Messages.Events;

public sealed record StockReservationFailedEvent : MessageBase
{
    public override string MessageType => nameof(StockReservationFailedEvent);
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
