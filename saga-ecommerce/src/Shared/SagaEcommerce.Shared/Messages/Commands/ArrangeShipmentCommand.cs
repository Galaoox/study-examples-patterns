namespace SagaEcommerce.Shared.Messages.Commands;

public sealed record ArrangeShipmentCommand : MessageBase
{
    public override string MessageType => nameof(ArrangeShipmentCommand);
    public Guid OrderId { get; init; }
    public string ShippingAddress { get; init; } = string.Empty;
}
