using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SagaEcommerce.Infrastructure.Idempotency;
using SagaEcommerce.Infrastructure.Messaging;

namespace SagaEcommerce.Infrastructure.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRabbitMqMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.AddSingleton<IMessageBus, RabbitMqMessageBus>();
        return services;
    }

    public static IServiceCollection AddIdempotency<TContext>(this IServiceCollection services, string connectionString)
        where TContext : IdempotencyDbContext
    {
        services.AddDbContext<TContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IIdempotencyStore, EfIdempotencyStore<TContext>>();
        return services;
    }
}
