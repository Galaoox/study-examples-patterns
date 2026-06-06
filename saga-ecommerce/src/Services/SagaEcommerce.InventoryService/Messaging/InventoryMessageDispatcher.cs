using SagaEcommerce.InventoryService.Handlers;
using SagaEcommerce.Shared.Messages;
using SagaEcommerce.Shared.Messages.Commands;

namespace SagaEcommerce.InventoryService.Messaging;

public static class InventoryMessageDispatcher
{
    public static async Task DispatchAsync(IServiceProvider services, string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var messageType = doc.RootElement.GetProperty("messageType").GetString()
            ?? throw new InvalidOperationException("messageType missing");

        var handler = services.GetRequiredService<InventoryCommandHandler>();
        var message = MessageSerializer.DeserializeByType(json, messageType);

        switch (message)
        {
            case ReserveStockCommand cmd:
                await handler.HandleReserveAsync(cmd, CancellationToken.None);
                break;
            case ReleaseStockCommand cmd:
                await handler.HandleReleaseAsync(cmd, CancellationToken.None);
                break;
        }
    }
}
