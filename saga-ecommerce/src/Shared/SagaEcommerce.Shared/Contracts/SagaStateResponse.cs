using SagaEcommerce.Shared.Saga;

namespace SagaEcommerce.Shared.Contracts;

public sealed record SagaStateResponse(
    Guid SagaId,
    SagaStatus Status,
    Guid? OrderId,
    Guid? PaymentId,
    Guid? ReservationId,
    Guid? ShipmentId,
    string? TrackingNumber,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime? CompletedAt);
