using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SagaEcommerce.Shared.Constants;
using SagaEcommerce.Shared.Messages;

namespace SagaEcommerce.Infrastructure.Messaging;

public sealed class RabbitMqConsumerHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly RabbitMqMessageBus _messageBus;
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqConsumerHostedService> _logger;
    private readonly string _queueName;
    private readonly string[] _bindingKeys;
    private readonly Func<IServiceProvider, string, Task> _dispatch;

    public RabbitMqConsumerHostedService(
        IServiceProvider serviceProvider,
        IMessageBus messageBus,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConsumerHostedService> logger,
        string queueName,
        string[] bindingKeys,
        Func<IServiceProvider, string, Task> dispatch)
    {
        _serviceProvider = serviceProvider;
        _messageBus = (RabbitMqMessageBus)messageBus;
        _options = options.Value;
        _logger = logger;
        _queueName = queueName;
        _bindingKeys = bindingKeys;
        _dispatch = dispatch;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await WaitForBrokerAsync(stoppingToken);

        var channel = await _messageBus.GetChannelAsync(stoppingToken);

        await channel.QueueDeclareAsync(
            _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        foreach (var key in _bindingKeys)
        {
            await channel.QueueBindAsync(
                _queueName,
                Exchanges.Saga,
                key,
                cancellationToken: stoppingToken);
        }

        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = Encoding.UTF8.GetString(ea.Body.ToArray());
            var messageType = ea.BasicProperties.Type ?? string.Empty;

            try
            {
                using var scope = _serviceProvider.CreateScope();
                await _dispatch(scope.ServiceProvider, body);
                await channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message {MessageType} from {Queue}", messageType, _queueName);
                await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: true, stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(_queueName, autoAck: false, consumer, stoppingToken);
        _logger.LogInformation("Consumer listening on queue {Queue}", _queueName);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // shutdown
        }
    }

    private async Task WaitForBrokerAsync(CancellationToken cancellationToken)
    {
        const int maxAttempts = 30;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                _ = await _messageBus.GetChannelAsync(cancellationToken);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RabbitMQ not ready (attempt {Attempt}/{Max})", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }

        throw new InvalidOperationException("RabbitMQ broker is not available.");
    }
}
