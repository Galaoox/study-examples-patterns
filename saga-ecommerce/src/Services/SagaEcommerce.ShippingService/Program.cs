using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Extensions;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.Shared.Constants;
using SagaEcommerce.ShippingService.Configuration;
using SagaEcommerce.ShippingService.Handlers;
using SagaEcommerce.ShippingService.Messaging;
using SagaEcommerce.ShippingService.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=sagadb;Username=saga;Password=saga123";

builder.Services.Configure<SimulationOptions>(options =>
{
    options.FailShipment = builder.Configuration.GetValue("SIMULATE_SHIPPING_FAILURE", false)
        || builder.Configuration.GetValue<bool>($"{SimulationOptions.SectionName}:FailShipment");
});

builder.Services.AddRabbitMqMessaging(builder.Configuration);
builder.Services.AddDbContext<ShippingDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IIdempotencyStore, EfIdempotencyStore<ShippingDbContext>>();
builder.Services.AddScoped<ShippingCommandHandler>();

builder.Services.AddHostedService(sp => new RabbitMqConsumerHostedService(
    sp,
    sp.GetRequiredService<IMessageBus>(),
    Microsoft.Extensions.Options.Options.Create(
        builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()
        ?? new RabbitMqOptions()),
    sp.GetRequiredService<ILogger<RabbitMqConsumerHostedService>>(),
    Queues.ShippingCommands,
    [RoutingKeys.ArrangeShipment, RoutingKeys.CancelShipment],
    ShippingMessageDispatcher.DispatchAsync));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShippingDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "shipping" }));
app.Run();
