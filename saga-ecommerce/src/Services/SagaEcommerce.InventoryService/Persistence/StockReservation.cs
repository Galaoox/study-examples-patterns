namespace SagaEcommerce.InventoryService.Persistence;

public enum ReservationStatus
{
    Active = 0,
    Released = 1
}

public sealed class StockReservation
{
    public Guid ReservationId { get; set; }
    public Guid SagaId { get; set; }
    public Guid OrderId { get; set; }
    public string ProductSku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public ReservationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
