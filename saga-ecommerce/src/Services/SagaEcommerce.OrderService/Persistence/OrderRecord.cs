namespace SagaEcommerce.OrderService.Persistence;

public enum OrderStatus
{
    Pending = 0,
    Created = 1,
    Cancelled = 2
}

public sealed class OrderRecord
{
    public Guid OrderId { get; set; }
    public Guid SagaId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public string ProductSku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalAmount { get; set; }
    public string ShippingAddress { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}
