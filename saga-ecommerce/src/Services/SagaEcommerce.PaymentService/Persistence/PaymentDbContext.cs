using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Idempotency;

namespace SagaEcommerce.PaymentService.Persistence;

public sealed class PaymentDbContext : IdempotencyDbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }

    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PaymentRecord>(entity =>
        {
            entity.ToTable("payments", "payments");
            entity.HasKey(x => x.PaymentId);
            entity.HasIndex(x => x.SagaId);
            entity.HasIndex(x => x.OrderId);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
        });
    }
}
