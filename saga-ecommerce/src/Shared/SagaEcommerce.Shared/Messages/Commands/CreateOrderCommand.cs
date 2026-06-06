namespace SagaEcommerce.Shared.Messages.Commands;

public sealed record CreateOrderCommand : MessageBase
{
    public override string MessageType => nameof(CreateOrderCommand);
    public required string CustomerEmail { get; init; }
    public required string ProductSku { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public string ShippingAddress { get; init; } = string.Empty;
}
