using SagaEcommerce.Shared.Messages;
using SagaEcommerce.Shared.Messages.Commands;
using SagaEcommerce.ShippingService.Handlers;

namespace SagaEcommerce.ShippingService.Messaging;

public static class ShippingMessageDispatcher
{
    public static async Task DispatchAsync(IServiceProvider services, string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var messageType = doc.RootElement.GetProperty("messageType").GetString()
            ?? throw new InvalidOperationException("messageType missing");

        var handler = services.GetRequiredService<ShippingCommandHandler>();
        var message = MessageSerializer.DeserializeByType(json, messageType);

        switch (message)
        {
            case ArrangeShipmentCommand cmd:
                await handler.HandleArrangeAsync(cmd, CancellationToken.None);
                break;
            case CancelShipmentCommand cmd:
                await handler.HandleCancelAsync(cmd, CancellationToken.None);
                break;
        }
    }
}
