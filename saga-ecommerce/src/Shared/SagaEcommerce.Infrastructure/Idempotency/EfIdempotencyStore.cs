using Microsoft.EntityFrameworkCore;

namespace SagaEcommerce.Infrastructure.Idempotency;

public sealed class EfIdempotencyStore<TContext> : IIdempotencyStore where TContext : IdempotencyDbContext
{
    private readonly TContext _db;

    public EfIdempotencyStore(TContext db) => _db = db;

    public async Task<bool> TryMarkProcessedAsync(
        Guid messageId,
        string messageType,
        Guid sagaId,
        CancellationToken cancellationToken = default)
    {
        if (await _db.ProcessedMessages.AnyAsync(x => x.MessageId == messageId, cancellationToken))
            return false;

        _db.ProcessedMessages.Add(new ProcessedMessage
        {
            MessageId = messageId,
            MessageType = messageType,
            SagaId = sagaId,
            ProcessedAt = DateTime.UtcNow
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }
}
