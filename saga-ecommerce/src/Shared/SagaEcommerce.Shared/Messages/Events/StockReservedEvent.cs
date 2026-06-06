namespace SagaEcommerce.Shared.Messages.Events;

public sealed record StockReservedEvent : MessageBase
{
    public override string MessageType => nameof(StockReservedEvent);
    public Guid OrderId { get; init; }
    public Guid ReservationId { get; init; }
    public required string ProductSku { get; init; }
    public int Quantity { get; init; }
}
