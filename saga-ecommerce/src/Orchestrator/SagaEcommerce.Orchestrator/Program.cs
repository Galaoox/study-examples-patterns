using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Extensions;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.Orchestrator.Messaging;
using SagaEcommerce.Orchestrator.Persistence;
using SagaEcommerce.Orchestrator.Saga;
using SagaEcommerce.Shared.Constants;
using SagaEcommerce.Shared.Contracts;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=sagadb;Username=saga;Password=saga123";

builder.Services.AddRabbitMqMessaging(builder.Configuration);
builder.Services.AddDbContext<OrchestratorDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IIdempotencyStore, EfIdempotencyStore<OrchestratorDbContext>>();
builder.Services.AddScoped<SagaOrchestratorService>();

builder.Services.AddHostedService(sp => new RabbitMqConsumerHostedService(
    sp,
    sp.GetRequiredService<IMessageBus>(),
    Microsoft.Extensions.Options.Options.Create(
        builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()
        ?? new RabbitMqOptions()),
    sp.GetRequiredService<ILogger<RabbitMqConsumerHostedService>>(),
    Queues.OrchestratorEvents,
    [
        RoutingKeys.OrderCreated,
        RoutingKeys.OrderCreationFailed,
        RoutingKeys.OrderCancelled,
        RoutingKeys.PaymentProcessed,
        RoutingKeys.PaymentFailed,
        RoutingKeys.PaymentRefunded,
        RoutingKeys.StockReserved,
        RoutingKeys.StockReservationFailed,
        RoutingKeys.StockReleased,
        RoutingKeys.ShipmentArranged,
        RoutingKeys.ShipmentFailed,
        RoutingKeys.ShipmentCancelled
    ],
    OrchestratorMessageDispatcher.DispatchAsync));

builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrchestratorDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "orchestrator" }));

app.MapPost("/api/sagas", async (StartSagaRequest request, SagaOrchestratorService saga, CancellationToken ct) =>
{
    var result = await saga.StartSagaAsync(request, ct);
    return Results.Accepted($"/api/sagas/{result.SagaId}", result);
});

app.MapGet("/api/sagas/{sagaId:guid}", async (Guid sagaId, SagaOrchestratorService saga, CancellationToken ct) =>
{
    var result = await saga.GetSagaAsync(sagaId, ct);
    return result is null ? Results.NotFound() : Results.Ok(result);
});

app.Run();
