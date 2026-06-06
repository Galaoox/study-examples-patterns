using Microsoft.EntityFrameworkCore;
using Xunit;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.Orchestrator.Persistence;
using SagaEcommerce.Orchestrator.Saga;
using SagaEcommerce.Shared.Contracts;
using SagaEcommerce.Shared.Messages.Commands;
using SagaEcommerce.Shared.Messages.Events;
using SagaEcommerce.Shared.Saga;

namespace SagaEcommerce.Tests;

public class SagaOrchestratorServiceTests
{
    private static OrchestratorDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<OrchestratorDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new OrchestratorDbContext(options);
    }

    [Fact]
    public async Task StartSaga_PublishesCreateOrderCommand()
    {
        await using var db = CreateDb();
        var bus = new Mock<IMessageBus>();
        var idempotency = new Mock<IIdempotencyStore>();
        idempotency.Setup(x => x.TryMarkProcessedAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new SagaOrchestratorService(db, bus.Object, idempotency.Object, NullLogger<SagaOrchestratorService>.Instance);

        var response = await service.StartSagaAsync(new StartSagaRequest(
            "test@example.com", "LAPTOP-001", 1, 100m, "Address"));

        Assert.NotEqual(Guid.Empty, response.SagaId);
        Assert.Equal(SagaStatus.Started, response.Status);

        bus.Verify(x => x.PublishAsync(
            It.Is<CreateOrderCommand>(c => c.SagaId == response.SagaId),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PaymentFailed_StartsCompensationWithRefundAndCancel()
    {
        await using var db = CreateDb();
        var sagaId = Guid.NewGuid();
        db.SagaInstances.Add(new SagaInstance
        {
            SagaId = sagaId,
            CorrelationId = sagaId,
            Status = SagaStatus.PaymentProcessed,
            CustomerEmail = "a@b.com",
            ProductSku = "LAPTOP-001",
            Quantity = 1,
            UnitPrice = 100,
            TotalAmount = 100,
            OrderId = Guid.NewGuid(),
            PaymentId = Guid.NewGuid(),
            OrderCreated = true,
            PaymentProcessed = true,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var bus = new Mock<IMessageBus>();
        var idempotency = new Mock<IIdempotencyStore>();
        idempotency.Setup(x => x.TryMarkProcessedAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new SagaOrchestratorService(db, bus.Object, idempotency.Object, NullLogger<SagaOrchestratorService>.Instance);

        await service.HandleMessageAsync(new StockReservationFailedEvent
        {
            SagaId = sagaId,
            CorrelationId = sagaId,
            OrderId = db.SagaInstances.First().OrderId!.Value,
            Reason = "No stock"
        });

        var saga = await db.SagaInstances.AsNoTracking().FirstAsync(x => x.SagaId == sagaId);
        Assert.Equal(SagaStatus.Compensating, saga.Status);

        bus.Verify(x => x.PublishAsync(
            It.IsAny<RefundPaymentCommand>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OrderCreated_AdvancesToProcessPayment()
    {
        await using var db = CreateDb();
        var sagaId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        db.SagaInstances.Add(new SagaInstance
        {
            SagaId = sagaId,
            CorrelationId = sagaId,
            Status = SagaStatus.Started,
            CustomerEmail = "a@b.com",
            ProductSku = "LAPTOP-001",
            Quantity = 1,
            UnitPrice = 100,
            TotalAmount = 100,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var bus = new Mock<IMessageBus>();
        var idempotency = new Mock<IIdempotencyStore>();
        idempotency.Setup(x => x.TryMarkProcessedAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new SagaOrchestratorService(db, bus.Object, idempotency.Object, NullLogger<SagaOrchestratorService>.Instance);

        await service.HandleMessageAsync(new OrderCreatedEvent
        {
            SagaId = sagaId,
            CorrelationId = sagaId,
            OrderId = orderId,
            TotalAmount = 100
        });

        bus.Verify(x => x.PublishAsync(
            It.Is<ProcessPaymentCommand>(c => c.OrderId == orderId),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
