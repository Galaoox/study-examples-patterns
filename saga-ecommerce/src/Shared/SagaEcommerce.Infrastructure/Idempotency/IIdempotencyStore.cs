namespace SagaEcommerce.Infrastructure.Idempotency;

public interface IIdempotencyStore
{
    Task<bool> TryMarkProcessedAsync(Guid messageId, string messageType, Guid sagaId, CancellationToken cancellationToken = default);
}
