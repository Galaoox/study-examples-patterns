namespace SagaEcommerce.Shared.Messages.Events;

public sealed record PaymentFailedEvent : MessageBase
{
    public override string MessageType => nameof(PaymentFailedEvent);
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}
