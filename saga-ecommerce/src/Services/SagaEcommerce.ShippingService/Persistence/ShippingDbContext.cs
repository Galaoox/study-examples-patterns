using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Idempotency;

namespace SagaEcommerce.ShippingService.Persistence;

public sealed class ShippingDbContext : IdempotencyDbContext
{
    public ShippingDbContext(DbContextOptions<ShippingDbContext> options) : base(options) { }

    public DbSet<ShipmentRecord> Shipments => Set<ShipmentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ShipmentRecord>(entity =>
        {
            entity.ToTable("shipments", "shipping");
            entity.HasKey(x => x.ShipmentId);
            entity.HasIndex(x => x.SagaId);
            entity.Property(x => x.TrackingNumber).HasMaxLength(64);
        });
    }
}
