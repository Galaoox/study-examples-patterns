using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.OrderService.Configuration;
using SagaEcommerce.OrderService.Persistence;
using SagaEcommerce.Shared.Constants;
using SagaEcommerce.Shared.Messages.Commands;
using SagaEcommerce.Shared.Messages.Events;

namespace SagaEcommerce.OrderService.Handlers;

public sealed class OrderCommandHandler
{
    private readonly OrderDbContext _db;
    private readonly IMessageBus _bus;
    private readonly IIdempotencyStore _idempotency;
    private readonly SimulationOptions _simulation;
    private readonly ILogger<OrderCommandHandler> _logger;

    public OrderCommandHandler(
        OrderDbContext db,
        IMessageBus bus,
        IIdempotencyStore idempotency,
        IOptions<SimulationOptions> simulation,
        ILogger<OrderCommandHandler> logger)
    {
        _db = db;
        _bus = bus;
        _idempotency = idempotency;
        _simulation = simulation.Value;
        _logger = logger;
    }

    public async Task HandleCreateAsync(CreateOrderCommand command, CancellationToken ct)
    {
        if (!await _idempotency.TryMarkProcessedAsync(command.MessageId, command.MessageType, command.SagaId, ct))
            return;

        if (_simulation.FailOrderCreation)
        {
            await _bus.PublishAsync(new OrderCreationFailedEvent
            {
                SagaId = command.SagaId,
                CorrelationId = command.CorrelationId,
                Reason = "Simulated order creation failure"
            }, RoutingKeys.OrderCreationFailed, ct);
            return;
        }

        var existing = await _db.Orders.FirstOrDefaultAsync(x => x.SagaId == command.SagaId, ct);
        if (existing is not null)
        {
            await PublishCreated(existing, command, ct);
            return;
        }

        var orderId = Guid.NewGuid();
        var total = command.UnitPrice * command.Quantity;
        var order = new OrderRecord
        {
            OrderId = orderId,
            SagaId = command.SagaId,
            CustomerEmail = command.CustomerEmail,
            ProductSku = command.ProductSku,
            Quantity = command.Quantity,
            UnitPrice = command.UnitPrice,
            TotalAmount = total,
            ShippingAddress = command.ShippingAddress,
            Status = OrderStatus.Created,
            CreatedAt = DateTime.UtcNow
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);
        await PublishCreated(order, command, ct);
        _logger.LogInformation("Order {OrderId} created for saga {SagaId}", orderId, command.SagaId);
    }

    public async Task HandleCancelAsync(CancelOrderCommand command, CancellationToken ct)
    {
        if (!await _idempotency.TryMarkProcessedAsync(command.MessageId, command.MessageType, command.SagaId, ct))
            return;

        var order = await _db.Orders.FirstOrDefaultAsync(x => x.OrderId == command.OrderId, ct);
        if (order is null)
            return;

        if (order.Status == OrderStatus.Cancelled)
        {
            await PublishCancelled(order, command, ct);
            return;
        }

        order.Status = OrderStatus.Cancelled;
        await _db.SaveChangesAsync(ct);
        await PublishCancelled(order, command, ct);
        _logger.LogInformation("Order {OrderId} cancelled (compensation)", command.OrderId);
    }

    private Task PublishCreated(OrderRecord order, CreateOrderCommand command, CancellationToken ct) =>
        _bus.PublishAsync(new OrderCreatedEvent
        {
            SagaId = command.SagaId,
            CorrelationId = command.CorrelationId,
            OrderId = order.OrderId,
            TotalAmount = order.TotalAmount
        }, RoutingKeys.OrderCreated, ct);

    private Task PublishCancelled(OrderRecord order, CancelOrderCommand command, CancellationToken ct) =>
        _bus.PublishAsync(new OrderCancelledEvent
        {
            SagaId = command.SagaId,
            CorrelationId = command.CorrelationId,
            OrderId = order.OrderId
        }, RoutingKeys.OrderCancelled, ct);
}
