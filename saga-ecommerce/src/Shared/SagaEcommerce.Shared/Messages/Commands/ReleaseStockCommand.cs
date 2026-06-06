namespace SagaEcommerce.Shared.Messages.Commands;

public sealed record ReleaseStockCommand : MessageBase
{
    public override string MessageType => nameof(ReleaseStockCommand);
    public Guid OrderId { get; init; }
    public Guid ReservationId { get; init; }
    public required string ProductSku { get; init; }
    public int Quantity { get; init; }
}
