using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.PaymentService.Configuration;
using SagaEcommerce.PaymentService.Persistence;
using SagaEcommerce.Shared.Constants;
using SagaEcommerce.Shared.Messages.Commands;
using SagaEcommerce.Shared.Messages.Events;

namespace SagaEcommerce.PaymentService.Handlers;

public sealed class PaymentCommandHandler
{
    private readonly PaymentDbContext _db;
    private readonly IMessageBus _bus;
    private readonly IIdempotencyStore _idempotency;
    private readonly SimulationOptions _simulation;
    private readonly ILogger<PaymentCommandHandler> _logger;

    public PaymentCommandHandler(
        PaymentDbContext db,
        IMessageBus bus,
        IIdempotencyStore idempotency,
        IOptions<SimulationOptions> simulation,
        ILogger<PaymentCommandHandler> logger)
    {
        _db = db;
        _bus = bus;
        _idempotency = idempotency;
        _simulation = simulation.Value;
        _logger = logger;
    }

    public async Task HandleProcessAsync(ProcessPaymentCommand command, CancellationToken ct)
    {
        if (!await _idempotency.TryMarkProcessedAsync(command.MessageId, command.MessageType, command.SagaId, ct))
            return;

        if (_simulation.FailPayment)
        {
            await _bus.PublishAsync(new PaymentFailedEvent
            {
                SagaId = command.SagaId,
                CorrelationId = command.CorrelationId,
                OrderId = command.OrderId,
                Reason = "Simulated payment failure"
            }, RoutingKeys.PaymentFailed, ct);
            return;
        }

        var existing = await _db.Payments.FirstOrDefaultAsync(
            x => x.SagaId == command.SagaId && x.Status == PaymentStatus.Captured, ct);

        if (existing is not null)
        {
            await PublishProcessed(existing, command, ct);
            return;
        }

        var payment = new PaymentRecord
        {
            PaymentId = Guid.NewGuid(),
            SagaId = command.SagaId,
            OrderId = command.OrderId,
            Amount = command.Amount,
            CustomerEmail = command.CustomerEmail,
            Status = PaymentStatus.Captured,
            CreatedAt = DateTime.UtcNow
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);
        await PublishProcessed(payment, command, ct);
        _logger.LogInformation("Payment {PaymentId} captured for order {OrderId}", payment.PaymentId, command.OrderId);
    }

    public async Task HandleRefundAsync(RefundPaymentCommand command, CancellationToken ct)
    {
        if (!await _idempotency.TryMarkProcessedAsync(command.MessageId, command.MessageType, command.SagaId, ct))
            return;

        var payment = await _db.Payments.FirstOrDefaultAsync(x => x.PaymentId == command.PaymentId, ct);
        if (payment is null)
            return;

        if (payment.Status == PaymentStatus.Refunded)
        {
            await PublishRefunded(payment, command, ct);
            return;
        }

        payment.Status = PaymentStatus.Refunded;
        await _db.SaveChangesAsync(ct);
        await PublishRefunded(payment, command, ct);
        _logger.LogInformation("Payment {PaymentId} refunded (compensation)", command.PaymentId);
    }

    private Task PublishProcessed(PaymentRecord payment, ProcessPaymentCommand command, CancellationToken ct) =>
        _bus.PublishAsync(new PaymentProcessedEvent
        {
            SagaId = command.SagaId,
            CorrelationId = command.CorrelationId,
            OrderId = payment.OrderId,
            PaymentId = payment.PaymentId,
            Amount = payment.Amount
        }, RoutingKeys.PaymentProcessed, ct);

    private Task PublishRefunded(PaymentRecord payment, RefundPaymentCommand command, CancellationToken ct) =>
        _bus.PublishAsync(new PaymentRefundedEvent
        {
            SagaId = command.SagaId,
            CorrelationId = command.CorrelationId,
            OrderId = payment.OrderId,
            PaymentId = payment.PaymentId
        }, RoutingKeys.PaymentRefunded, ct);
}
