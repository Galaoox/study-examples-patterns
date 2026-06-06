namespace SagaEcommerce.Shared.Messages.Commands;

public sealed record CancelOrderCommand : MessageBase
{
    public override string MessageType => nameof(CancelOrderCommand);
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
