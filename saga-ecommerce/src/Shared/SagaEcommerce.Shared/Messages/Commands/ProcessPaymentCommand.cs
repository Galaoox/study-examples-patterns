namespace SagaEcommerce.Shared.Messages.Commands;

public sealed record ProcessPaymentCommand : MessageBase
{
    public override string MessageType => nameof(ProcessPaymentCommand);
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
    public string CustomerEmail { get; init; } = string.Empty;
}
