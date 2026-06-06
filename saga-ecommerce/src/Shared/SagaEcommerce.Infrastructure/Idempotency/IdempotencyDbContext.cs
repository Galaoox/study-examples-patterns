using Microsoft.EntityFrameworkCore;

namespace SagaEcommerce.Infrastructure.Idempotency;

public class IdempotencyDbContext : DbContext
{
    public IdempotencyDbContext(DbContextOptions options) : base(options) { }

    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProcessedMessage>(entity =>
        {
            entity.ToTable("processed_messages");
            entity.HasKey(x => x.MessageId);
            entity.Property(x => x.MessageType).HasMaxLength(128).IsRequired();
        });
    }
}
