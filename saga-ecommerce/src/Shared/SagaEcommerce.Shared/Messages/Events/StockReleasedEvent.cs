namespace SagaEcommerce.Shared.Messages.Events;

public sealed record StockReleasedEvent : MessageBase
{
    public override string MessageType => nameof(StockReleasedEvent);
    public Guid OrderId { get; init; }
    public Guid ReservationId { get; init; }
}
