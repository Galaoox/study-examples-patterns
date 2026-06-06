using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.Orchestrator.Persistence;
using SagaEcommerce.Shared.Constants;
using SagaEcommerce.Shared.Contracts;
using SagaEcommerce.Shared.Messages;
using SagaEcommerce.Shared.Messages.Commands;
using SagaEcommerce.Shared.Messages.Events;
using SagaEcommerce.Shared.Saga;

namespace SagaEcommerce.Orchestrator.Saga;

public sealed class SagaOrchestratorService
{
    private readonly OrchestratorDbContext _db;
    private readonly IMessageBus _bus;
    private readonly IIdempotencyStore _idempotency;
    private readonly ILogger<SagaOrchestratorService> _logger;

    public SagaOrchestratorService(
        OrchestratorDbContext db,
        IMessageBus bus,
        IIdempotencyStore idempotency,
        ILogger<SagaOrchestratorService> logger)
    {
        _db = db;
        _bus = bus;
        _idempotency = idempotency;
        _logger = logger;
    }

    public async Task<SagaStateResponse> StartSagaAsync(StartSagaRequest request, CancellationToken ct = default)
    {
        var sagaId = Guid.NewGuid();
        var correlationId = sagaId;
        var total = request.UnitPrice * request.Quantity;

        var saga = new SagaInstance
        {
            SagaId = sagaId,
            CorrelationId = correlationId,
            Status = SagaStatus.Started,
            CustomerEmail = request.CustomerEmail,
            ProductSku = request.ProductSku,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            ShippingAddress = request.ShippingAddress,
            TotalAmount = total,
            CreatedAt = DateTime.UtcNow
        };

        _db.SagaInstances.Add(saga);
        await _db.SaveChangesAsync(ct);

        await _bus.PublishAsync(new CreateOrderCommand
        {
            SagaId = sagaId,
            CorrelationId = correlationId,
            CustomerEmail = request.CustomerEmail,
            ProductSku = request.ProductSku,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            ShippingAddress = request.ShippingAddress
        }, RoutingKeys.CreateOrder, ct);

        _logger.LogInformation("Saga {SagaId} started", sagaId);
        return ToResponse(saga);
    }

    public async Task<SagaStateResponse?> GetSagaAsync(Guid sagaId, CancellationToken ct = default)
    {
        var saga = await _db.SagaInstances.AsNoTracking().FirstOrDefaultAsync(x => x.SagaId == sagaId, ct);
        return saga is null ? null : ToResponse(saga);
    }

    public async Task HandleMessageAsync(IMessage message, CancellationToken ct = default)
    {
        if (!await _idempotency.TryMarkProcessedAsync(message.MessageId, message.MessageType, message.SagaId, ct))
        {
            _logger.LogWarning("Duplicate message {MessageId} skipped", message.MessageId);
            return;
        }

        var saga = await _db.SagaInstances.FirstOrDefaultAsync(x => x.SagaId == message.SagaId, ct)
            ?? throw new InvalidOperationException($"Saga {message.SagaId} not found");

        switch (message)
        {
            case OrderCreatedEvent e:
                await OnOrderCreated(saga, e, ct);
                break;
            case OrderCreationFailedEvent e:
                await FailSaga(saga, e.Reason, ct);
                break;
            case PaymentProcessedEvent e:
                await OnPaymentProcessed(saga, e, ct);
                break;
            case PaymentFailedEvent e:
                await BeginCompensation(saga, e.Reason, ct);
                break;
            case StockReservedEvent e:
                await OnStockReserved(saga, e, ct);
                break;
            case StockReservationFailedEvent e:
                await BeginCompensation(saga, e.Reason, ct);
                break;
            case ShipmentArrangedEvent e:
                await OnShipmentArranged(saga, e, ct);
                break;
            case ShipmentFailedEvent e:
                await BeginCompensation(saga, e.Reason, ct);
                break;
            case ShipmentCancelledEvent:
                saga.ShipmentArranged = false;
                saga.CurrentCompensation = null;
                await _db.SaveChangesAsync(ct);
                await ContinueCompensation(saga, ct);
                break;
            case StockReleasedEvent:
                saga.StockReserved = false;
                saga.CurrentCompensation = null;
                await _db.SaveChangesAsync(ct);
                await ContinueCompensation(saga, ct);
                break;
            case PaymentRefundedEvent:
                saga.PaymentProcessed = false;
                saga.CurrentCompensation = null;
                await _db.SaveChangesAsync(ct);
                await ContinueCompensation(saga, ct);
                break;
            case OrderCancelledEvent:
                saga.OrderCreated = false;
                await FinishCompensation(saga, ct);
                break;
            default:
                _logger.LogDebug("Ignoring message {MessageType}", message.MessageType);
                break;
        }
    }

    private async Task OnOrderCreated(SagaInstance saga, OrderCreatedEvent e, CancellationToken ct)
    {
        saga.OrderId = e.OrderId;
        saga.TotalAmount = e.TotalAmount;
        saga.OrderCreated = true;
        saga.Status = SagaStatus.OrderCreated;
        await _db.SaveChangesAsync(ct);

        await _bus.PublishAsync(new ProcessPaymentCommand
        {
            SagaId = saga.SagaId,
            CorrelationId = saga.CorrelationId,
            OrderId = e.OrderId,
            Amount = e.TotalAmount,
            CustomerEmail = saga.CustomerEmail
        }, RoutingKeys.ProcessPayment, ct);
    }

    private async Task OnPaymentProcessed(SagaInstance saga, PaymentProcessedEvent e, CancellationToken ct)
    {
        saga.PaymentId = e.PaymentId;
        saga.PaymentProcessed = true;
        saga.Status = SagaStatus.PaymentProcessed;
        await _db.SaveChangesAsync(ct);

        await _bus.PublishAsync(new ReserveStockCommand
        {
            SagaId = saga.SagaId,
            CorrelationId = saga.CorrelationId,
            OrderId = e.OrderId,
            ProductSku = saga.ProductSku,
            Quantity = saga.Quantity
        }, RoutingKeys.ReserveStock, ct);
    }

    private async Task OnStockReserved(SagaInstance saga, StockReservedEvent e, CancellationToken ct)
    {
        saga.ReservationId = e.ReservationId;
        saga.StockReserved = true;
        saga.Status = SagaStatus.StockReserved;
        await _db.SaveChangesAsync(ct);

        await _bus.PublishAsync(new ArrangeShipmentCommand
        {
            SagaId = saga.SagaId,
            CorrelationId = saga.CorrelationId,
            OrderId = e.OrderId,
            ShippingAddress = saga.ShippingAddress
        }, RoutingKeys.ArrangeShipment, ct);
    }

    private async Task OnShipmentArranged(SagaInstance saga, ShipmentArrangedEvent e, CancellationToken ct)
    {
        saga.ShipmentId = e.ShipmentId;
        saga.TrackingNumber = e.TrackingNumber;
        saga.ShipmentArranged = true;
        saga.Status = SagaStatus.Completed;
        saga.CompletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Saga {SagaId} completed. Tracking={Tracking}", saga.SagaId, e.TrackingNumber);
    }

    private async Task BeginCompensation(SagaInstance saga, string reason, CancellationToken ct)
    {
        if (saga.Status is SagaStatus.Compensating or SagaStatus.Failed)
            return;

        saga.Status = SagaStatus.Compensating;
        saga.FailureReason = reason;
        await _db.SaveChangesAsync(ct);

        _logger.LogWarning("Saga {SagaId} compensating: {Reason}", saga.SagaId, reason);
        await ContinueCompensation(saga, ct);
    }

    private async Task ContinueCompensation(SagaInstance saga, CancellationToken ct)
    {
        saga = await _db.SagaInstances.FirstAsync(x => x.SagaId == saga.SagaId, ct);

        if (saga.ShipmentArranged && saga.ShipmentId.HasValue && saga.CurrentCompensation != "shipment")
        {
            saga.CurrentCompensation = "shipment";
            await _db.SaveChangesAsync(ct);
            await _bus.PublishAsync(new CancelShipmentCommand
            {
                SagaId = saga.SagaId,
                CorrelationId = saga.CorrelationId,
                OrderId = saga.OrderId ?? Guid.Empty,
                ShipmentId = saga.ShipmentId.Value,
                Reason = saga.FailureReason ?? "Saga compensation"
            }, RoutingKeys.CancelShipment, ct);
            return;
        }

        if (saga.StockReserved && saga.ReservationId.HasValue && saga.CurrentCompensation != "inventory")
        {
            saga.CurrentCompensation = "inventory";
            await _db.SaveChangesAsync(ct);
            await _bus.PublishAsync(new ReleaseStockCommand
            {
                SagaId = saga.SagaId,
                CorrelationId = saga.CorrelationId,
                OrderId = saga.OrderId ?? Guid.Empty,
                ReservationId = saga.ReservationId.Value,
                ProductSku = saga.ProductSku,
                Quantity = saga.Quantity
            }, RoutingKeys.ReleaseStock, ct);
            return;
        }

        if (saga.PaymentProcessed && saga.PaymentId.HasValue && saga.CurrentCompensation != "payment")
        {
            saga.CurrentCompensation = "payment";
            await _db.SaveChangesAsync(ct);
            await _bus.PublishAsync(new RefundPaymentCommand
            {
                SagaId = saga.SagaId,
                CorrelationId = saga.CorrelationId,
                OrderId = saga.OrderId ?? Guid.Empty,
                PaymentId = saga.PaymentId.Value,
                Amount = saga.TotalAmount,
                Reason = saga.FailureReason ?? "Saga compensation"
            }, RoutingKeys.RefundPayment, ct);
            return;
        }

        if (saga.OrderCreated && saga.OrderId.HasValue && saga.CurrentCompensation != "order")
        {
            saga.CurrentCompensation = "order";
            await _db.SaveChangesAsync(ct);
            await _bus.PublishAsync(new CancelOrderCommand
            {
                SagaId = saga.SagaId,
                CorrelationId = saga.CorrelationId,
                OrderId = saga.OrderId.Value,
                Reason = saga.FailureReason ?? "Saga compensation"
            }, RoutingKeys.CancelOrder, ct);
            return;
        }

        await FinishCompensation(saga, ct);
    }

    private async Task FinishCompensation(SagaInstance saga, CancellationToken ct)
    {
        saga.Status = SagaStatus.Failed;
        saga.CompletedAt = DateTime.UtcNow;
        saga.CurrentCompensation = null;
        await _db.SaveChangesAsync(ct);
        _logger.LogWarning("Saga {SagaId} failed after compensation", saga.SagaId);
    }

    private async Task FailSaga(SagaInstance saga, string reason, CancellationToken ct)
    {
        saga.Status = SagaStatus.Failed;
        saga.FailureReason = reason;
        saga.CompletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    public static SagaStateResponse ToResponse(SagaInstance saga) => new(
        saga.SagaId,
        saga.Status,
        saga.OrderId,
        saga.PaymentId,
        saga.ReservationId,
        saga.ShipmentId,
        saga.TrackingNumber,
        saga.FailureReason,
        saga.CreatedAt,
        saga.CompletedAt);
}
