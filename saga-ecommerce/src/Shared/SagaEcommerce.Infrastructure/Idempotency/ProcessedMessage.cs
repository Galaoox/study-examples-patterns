namespace SagaEcommerce.Infrastructure.Idempotency;

public sealed class ProcessedMessage
{
    public Guid MessageId { get; set; }
    public string MessageType { get; set; } = string.Empty;
    public Guid SagaId { get; set; }
    public DateTime ProcessedAt { get; set; }
}
