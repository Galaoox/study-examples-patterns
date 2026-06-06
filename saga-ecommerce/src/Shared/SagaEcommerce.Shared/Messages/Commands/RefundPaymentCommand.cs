namespace SagaEcommerce.Shared.Messages.Commands;

public sealed record RefundPaymentCommand : MessageBase
{
    public override string MessageType => nameof(RefundPaymentCommand);
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string Reason { get; init; } = string.Empty;
}
