namespace SagaEcommerce.Shared.Messages.Events;

public sealed record PaymentProcessedEvent : MessageBase
{
    public override string MessageType => nameof(PaymentProcessedEvent);
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
}
