namespace SagaEcommerce.InventoryService.Persistence;

public sealed class ProductStock
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int AvailableQuantity { get; set; }
}
