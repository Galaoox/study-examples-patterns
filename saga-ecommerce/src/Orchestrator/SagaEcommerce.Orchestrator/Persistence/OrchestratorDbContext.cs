using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Idempotency;

namespace SagaEcommerce.Orchestrator.Persistence;

public sealed class OrchestratorDbContext : IdempotencyDbContext
{
    public OrchestratorDbContext(DbContextOptions<OrchestratorDbContext> options) : base(options) { }

    public DbSet<SagaInstance> SagaInstances => Set<SagaInstance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<SagaInstance>(entity =>
        {
            entity.ToTable("saga_instances", "saga");
            entity.HasKey(x => x.SagaId);
            entity.Property(x => x.CustomerEmail).HasMaxLength(256);
            entity.Property(x => x.ProductSku).HasMaxLength(64);
            entity.Property(x => x.ShippingAddress).HasMaxLength(512);
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.HasIndex(x => x.Status);
        });
    }
}
