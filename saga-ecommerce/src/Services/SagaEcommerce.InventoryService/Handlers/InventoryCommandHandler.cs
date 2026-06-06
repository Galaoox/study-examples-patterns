using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.InventoryService.Configuration;
using SagaEcommerce.InventoryService.Persistence;
using SagaEcommerce.Shared.Constants;
using SagaEcommerce.Shared.Messages.Commands;
using SagaEcommerce.Shared.Messages.Events;

namespace SagaEcommerce.InventoryService.Handlers;

public sealed class InventoryCommandHandler
{
    private readonly InventoryDbContext _db;
    private readonly IMessageBus _bus;
    private readonly IIdempotencyStore _idempotency;
    private readonly SimulationOptions _simulation;
    private readonly ILogger<InventoryCommandHandler> _logger;

    public InventoryCommandHandler(
        InventoryDbContext db,
        IMessageBus bus,
        IIdempotencyStore idempotency,
        IOptions<SimulationOptions> simulation,
        ILogger<InventoryCommandHandler> logger)
    {
        _db = db;
        _bus = bus;
        _idempotency = idempotency;
        _simulation = simulation.Value;
        _logger = logger;
    }

    public async Task HandleReserveAsync(ReserveStockCommand command, CancellationToken ct)
    {
        if (!await _idempotency.TryMarkProcessedAsync(command.MessageId, command.MessageType, command.SagaId, ct))
            return;

        if (_simulation.FailReservation)
        {
            await _bus.PublishAsync(new StockReservationFailedEvent
            {
                SagaId = command.SagaId,
                CorrelationId = command.CorrelationId,
                OrderId = command.OrderId,
                Reason = "Simulated inventory reservation failure"
            }, RoutingKeys.StockReservationFailed, ct);
            return;
        }

        var existing = await _db.Reservations.FirstOrDefaultAsync(
            x => x.SagaId == command.SagaId && x.Status == ReservationStatus.Active, ct);

        if (existing is not null)
        {
            await PublishReserved(existing, command, ct);
            return;
        }

        var product = await _db.Products.FirstOrDefaultAsync(x => x.Sku == command.ProductSku, ct);
        if (product is null || product.AvailableQuantity < command.Quantity)
        {
            await _bus.PublishAsync(new StockReservationFailedEvent
            {
                SagaId = command.SagaId,
                CorrelationId = command.CorrelationId,
                OrderId = command.OrderId,
                Reason = product is null ? "Product not found" : "Insufficient stock"
            }, RoutingKeys.StockReservationFailed, ct);
            return;
        }

        product.AvailableQuantity -= command.Quantity;
        var reservation = new StockReservation
        {
            ReservationId = Guid.NewGuid(),
            SagaId = command.SagaId,
            OrderId = command.OrderId,
            ProductSku = command.ProductSku,
            Quantity = command.Quantity,
            Status = ReservationStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync(ct);
        await PublishReserved(reservation, command, ct);
        _logger.LogInformation("Stock reserved {ReservationId} for saga {SagaId}", reservation.ReservationId, command.SagaId);
    }

    public async Task HandleReleaseAsync(ReleaseStockCommand command, CancellationToken ct)
    {
        if (!await _idempotency.TryMarkProcessedAsync(command.MessageId, command.MessageType, command.SagaId, ct))
            return;

        var reservation = await _db.Reservations.FirstOrDefaultAsync(x => x.ReservationId == command.ReservationId, ct);
        if (reservation is null)
            return;

        if (reservation.Status == ReservationStatus.Released)
        {
            await PublishReleased(reservation, command, ct);
            return;
        }

        var product = await _db.Products.FirstOrDefaultAsync(x => x.Sku == reservation.ProductSku, ct);
        if (product is not null)
            product.AvailableQuantity += reservation.Quantity;

        reservation.Status = ReservationStatus.Released;
        await _db.SaveChangesAsync(ct);
        await PublishReleased(reservation, command, ct);
        _logger.LogInformation("Stock released {ReservationId} (compensation)", command.ReservationId);
    }

    private Task PublishReserved(StockReservation reservation, ReserveStockCommand command, CancellationToken ct) =>
        _bus.PublishAsync(new StockReservedEvent
        {
            SagaId = command.SagaId,
            CorrelationId = command.CorrelationId,
            OrderId = reservation.OrderId,
            ReservationId = reservation.ReservationId,
            ProductSku = reservation.ProductSku,
            Quantity = reservation.Quantity
        }, RoutingKeys.StockReserved, ct);

    private Task PublishReleased(StockReservation reservation, ReleaseStockCommand command, CancellationToken ct) =>
        _bus.PublishAsync(new StockReleasedEvent
        {
            SagaId = command.SagaId,
            CorrelationId = command.CorrelationId,
            OrderId = reservation.OrderId,
            ReservationId = reservation.ReservationId
        }, RoutingKeys.StockReleased, ct);
}
