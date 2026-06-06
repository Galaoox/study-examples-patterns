using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Extensions;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.InventoryService.Configuration;
using SagaEcommerce.InventoryService.Data;
using SagaEcommerce.InventoryService.Handlers;
using SagaEcommerce.InventoryService.Messaging;
using SagaEcommerce.InventoryService.Persistence;
using SagaEcommerce.Shared.Constants;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=sagadb;Username=saga;Password=saga123";

builder.Services.Configure<SimulationOptions>(options =>
{
    options.FailReservation = builder.Configuration.GetValue("SIMULATE_INVENTORY_FAILURE", false)
        || builder.Configuration.GetValue<bool>($"{SimulationOptions.SectionName}:FailReservation");
});

builder.Services.AddRabbitMqMessaging(builder.Configuration);
builder.Services.AddDbContext<InventoryDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IIdempotencyStore, EfIdempotencyStore<InventoryDbContext>>();
builder.Services.AddScoped<InventoryCommandHandler>();

builder.Services.AddHostedService(sp => new RabbitMqConsumerHostedService(
    sp,
    sp.GetRequiredService<IMessageBus>(),
    Microsoft.Extensions.Options.Options.Create(
        builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()
        ?? new RabbitMqOptions()),
    sp.GetRequiredService<ILogger<RabbitMqConsumerHostedService>>(),
    Queues.InventoryCommands,
    [RoutingKeys.ReserveStock, RoutingKeys.ReleaseStock],
    InventoryMessageDispatcher.DispatchAsync));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    await db.Database.EnsureCreatedAsync();
    await InventorySeed.SeedAsync(db);
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "inventory" }));
app.MapGet("/api/products", async (InventoryDbContext db) =>
    Results.Ok(await db.Products.AsNoTracking().ToListAsync()));

app.Run();
