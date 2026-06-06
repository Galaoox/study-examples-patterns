using SagaEcommerce.Shared.Saga;

namespace SagaEcommerce.Orchestrator.Persistence;

public sealed class SagaInstance
{
    public Guid SagaId { get; set; }
    public Guid CorrelationId { get; set; }
    public SagaStatus Status { get; set; }

    public string CustomerEmail { get; set; } = string.Empty;
    public string ProductSku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string ShippingAddress { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }

    public Guid? OrderId { get; set; }
    public Guid? PaymentId { get; set; }
    public Guid? ReservationId { get; set; }
    public Guid? ShipmentId { get; set; }
    public string? TrackingNumber { get; set; }

    public bool OrderCreated { get; set; }
    public bool PaymentProcessed { get; set; }
    public bool StockReserved { get; set; }
    public bool ShipmentArranged { get; set; }

    public string? FailureReason { get; set; }
    public string? CurrentCompensation { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
