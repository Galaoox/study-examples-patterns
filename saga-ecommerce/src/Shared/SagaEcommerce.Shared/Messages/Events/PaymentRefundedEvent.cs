namespace SagaEcommerce.Shared.Messages.Events;

public sealed record PaymentRefundedEvent : MessageBase
{
    public override string MessageType => nameof(PaymentRefundedEvent);
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
}
