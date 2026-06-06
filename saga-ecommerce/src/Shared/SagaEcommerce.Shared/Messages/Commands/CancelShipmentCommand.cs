namespace SagaEcommerce.Shared.Messages.Commands;

public sealed record CancelShipmentCommand : MessageBase
{
    public override string MessageType => nameof(CancelShipmentCommand);
    public Guid OrderId { get; init; }
    public Guid ShipmentId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
