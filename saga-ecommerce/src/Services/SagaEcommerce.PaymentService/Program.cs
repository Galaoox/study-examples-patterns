using Microsoft.EntityFrameworkCore;
using SagaEcommerce.Infrastructure.Extensions;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;
using SagaEcommerce.PaymentService.Configuration;
using SagaEcommerce.PaymentService.Handlers;
using SagaEcommerce.PaymentService.Messaging;
using SagaEcommerce.PaymentService.Persistence;
using SagaEcommerce.Shared.Constants;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Port=5432;Database=sagadb;Username=saga;Password=saga123";

builder.Services.Configure<SimulationOptions>(options =>
{
    options.FailPayment = builder.Configuration.GetValue("SIMULATE_PAYMENT_FAILURE", false)
        || builder.Configuration.GetValue<bool>($"{SimulationOptions.SectionName}:FailPayment");
});

builder.Services.AddRabbitMqMessaging(builder.Configuration);
builder.Services.AddDbContext<PaymentDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IIdempotencyStore, EfIdempotencyStore<PaymentDbContext>>();
builder.Services.AddScoped<PaymentCommandHandler>();

builder.Services.AddHostedService(sp => new RabbitMqConsumerHostedService(
    sp,
    sp.GetRequiredService<IMessageBus>(),
    Microsoft.Extensions.Options.Options.Create(
        builder.Configuration.GetSection(RabbitMqOptions.SectionName).Get<RabbitMqOptions>()
        ?? new RabbitMqOptions()),
    sp.GetRequiredService<ILogger<RabbitMqConsumerHostedService>>(),
    Queues.PaymentCommands,
    [RoutingKeys.ProcessPayment, RoutingKeys.RefundPayment],
    PaymentMessageDispatcher.DispatchAsync));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "payment" }));
app.Run();
