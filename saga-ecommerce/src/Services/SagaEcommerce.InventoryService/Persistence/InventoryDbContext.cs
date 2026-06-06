using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Idempotency;

namespace SagaEcommerce.InventoryService.Persistence;

public sealed class InventoryDbContext : IdempotencyDbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

    public DbSet<ProductStock> Products => Set<ProductStock>();
    public DbSet<StockReservation> Reservations => Set<StockReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProductStock>(entity =>
        {
            entity.ToTable("products", "inventory");
            entity.HasKey(x => x.Sku);
        });

        modelBuilder.Entity<StockReservation>(entity =>
        {
            entity.ToTable("reservations", "inventory");
            entity.HasKey(x => x.ReservationId);
            entity.HasIndex(x => x.SagaId);
        });
    }
}
