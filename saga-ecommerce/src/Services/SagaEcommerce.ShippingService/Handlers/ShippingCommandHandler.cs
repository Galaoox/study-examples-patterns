using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.Shared.Constants;
using SagaEcommerce.Shared.Messages.Commands;
using SagaEcommerce.Shared.Messages.Events;
using SagaEcommerce.ShippingService.Configuration;
using SagaEcommerce.ShippingService.Persistence;

namespace SagaEcommerce.ShippingService.Handlers;

public sealed class ShippingCommandHandler
{
    private readonly ShippingDbContext _db;
    private readonly IMessageBus _bus;
    private readonly IIdempotencyStore _idempotency;
    private readonly SimulationOptions _simulation;
    private readonly ILogger<ShippingCommandHandler> _logger;

    public ShippingCommandHandler(
        ShippingDbContext db,
        IMessageBus bus,
        IIdempotencyStore idempotency,
        IOptions<SimulationOptions> simulation,
        ILogger<ShippingCommandHandler> logger)
    {
        _db = db;
        _bus = bus;
        _idempotency = idempotency;
        _simulation = simulation.Value;
        _logger = logger;
    }

    public async Task HandleArrangeAsync(ArrangeShipmentCommand command, CancellationToken ct)
    {
        if (!await _idempotency.TryMarkProcessedAsync(command.MessageId, command.MessageType, command.SagaId, ct))
            return;

        if (_simulation.FailShipment)
        {
            await _bus.PublishAsync(new ShipmentFailedEvent
            {
                SagaId = command.SagaId,
                CorrelationId = command.CorrelationId,
                OrderId = command.OrderId,
                Reason = "Simulated shipment failure"
            }, RoutingKeys.ShipmentFailed, ct);
            return;
        }

        var existing = await _db.Shipments.FirstOrDefaultAsync(
            x => x.SagaId == command.SagaId && x.Status == ShipmentStatus.Scheduled, ct);

        if (existing is not null)
        {
            await PublishArranged(existing, command, ct);
            return;
        }

        var shipment = new ShipmentRecord
        {
            ShipmentId = Guid.NewGuid(),
            SagaId = command.SagaId,
            OrderId = command.OrderId,
            ShippingAddress = command.ShippingAddress,
            TrackingNumber = $"TRK-{Guid.NewGuid():N}"[..16].ToUpperInvariant(),
            Status = ShipmentStatus.Scheduled,
            CreatedAt = DateTime.UtcNow
        };

        _db.Shipments.Add(shipment);
        await _db.SaveChangesAsync(ct);
        await PublishArranged(shipment, command, ct);
        _logger.LogInformation("Shipment {ShipmentId} arranged for order {OrderId}", shipment.ShipmentId, command.OrderId);
    }

    public async Task HandleCancelAsync(CancelShipmentCommand command, CancellationToken ct)
    {
        if (!await _idempotency.TryMarkProcessedAsync(command.MessageId, command.MessageType, command.SagaId, ct))
            return;

        var shipment = await _db.Shipments.FirstOrDefaultAsync(x => x.ShipmentId == command.ShipmentId, ct);
        if (shipment is null)
            return;

        if (shipment.Status == ShipmentStatus.Cancelled)
        {
            await PublishCancelled(shipment, command, ct);
            return;
        }

        shipment.Status = ShipmentStatus.Cancelled;
        await _db.SaveChangesAsync(ct);
        await PublishCancelled(shipment, command, ct);
        _logger.LogInformation("Shipment {ShipmentId} cancelled (compensation)", command.ShipmentId);
    }

    private Task PublishArranged(ShipmentRecord shipment, ArrangeShipmentCommand command, CancellationToken ct) =>
        _bus.PublishAsync(new ShipmentArrangedEvent
        {
            SagaId = command.SagaId,
            CorrelationId = command.CorrelationId,
            OrderId = shipment.OrderId,
            ShipmentId = shipment.ShipmentId,
            TrackingNumber = shipment.TrackingNumber
        }, RoutingKeys.ShipmentArranged, ct);

    private Task PublishCancelled(ShipmentRecord shipment, CancelShipmentCommand command, CancellationToken ct) =>
        _bus.PublishAsync(new ShipmentCancelledEvent
        {
            SagaId = command.SagaId,
            CorrelationId = command.CorrelationId,
            OrderId = shipment.OrderId,
            ShipmentId = shipment.ShipmentId
        }, RoutingKeys.ShipmentCancelled, ct);
}
