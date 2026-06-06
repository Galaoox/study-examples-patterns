using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Idempotency;

namespace SagaEcommerce.OrderService.Persistence;

public sealed class OrderDbContext : IdempotencyDbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options) { }

    public DbSet<OrderRecord> Orders => Set<OrderRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<OrderRecord>(entity =>
        {
            entity.ToTable("orders", "orders");
            entity.HasKey(x => x.OrderId);
            entity.HasIndex(x => x.SagaId).IsUnique();
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
        });
    }
}
