namespace SagaEcommerce.ShippingService.Persistence;

public enum ShipmentStatus
{
    Scheduled = 0,
    Cancelled = 1
}

public sealed class ShipmentRecord
{
    public Guid ShipmentId { get; set; }
    public Guid SagaId { get; set; }
    public Guid OrderId { get; set; }
    public string ShippingAddress { get; set; } = string.Empty;
    public string TrackingNumber { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
