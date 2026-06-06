using SagaEcommerce.OrderService.Handlers;
using SagaEcommerce.Shared.Messages;
using SagaEcommerce.Shared.Messages.Commands;

namespace SagaEcommerce.OrderService.Messaging;

public static class OrderMessageDispatcher
{
    public static async Task DispatchAsync(IServiceProvider services, string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var messageType = doc.RootElement.GetProperty("messageType").GetString()
            ?? throw new InvalidOperationException("messageType missing");

        var handler = services.GetRequiredService<OrderCommandHandler>();
        var message = MessageSerializer.DeserializeByType(json, messageType);

        switch (message)
        {
            case CreateOrderCommand cmd:
                await handler.HandleCreateAsync(cmd, CancellationToken.None);
                break;
            case CancelOrderCommand cmd:
                await handler.HandleCancelAsync(cmd, CancellationToken.None);
                break;
        }
    }
}
