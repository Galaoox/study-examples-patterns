namespace SagaEcommerce.PaymentService.Persistence;

public enum PaymentStatus
{
    Captured = 0,
    Refunded = 1
}

public sealed class PaymentRecord
{
    public Guid PaymentId { get; set; }
    public Guid SagaId { get; set; }
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
