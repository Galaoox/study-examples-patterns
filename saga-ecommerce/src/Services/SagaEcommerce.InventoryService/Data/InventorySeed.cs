using Microsoft.EntityFrameworkCore;
using SagaEcommerce.InventoryService.Persistence;

namespace SagaEcommerce.InventoryService.Data;

public static class InventorySeed
{
    public static async Task SeedAsync(InventoryDbContext db)
    {
        if (await db.Products.AnyAsync())
            return;

        db.Products.AddRange(
            new ProductStock { Sku = "LAPTOP-001", Name = "Laptop Pro 14", AvailableQuantity = 50 },
            new ProductStock { Sku = "MOUSE-001", Name = "Wireless Mouse", AvailableQuantity = 200 },
            new ProductStock { Sku = "KEYBOARD-001", Name = "Mechanical Keyboard", AvailableQuantity = 100 });

        await db.SaveChangesAsync();
    }
}
