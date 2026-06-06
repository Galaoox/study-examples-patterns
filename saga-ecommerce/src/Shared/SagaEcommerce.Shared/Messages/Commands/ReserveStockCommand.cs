namespace SagaEcommerce.Shared.Messages.Commands;

public sealed record ReserveStockCommand : MessageBase
{
    public override string MessageType => nameof(ReserveStockCommand);
    public Guid OrderId { get; init; }
    public required string ProductSku { get; init; }
    public int Quantity { get; init; }
}
