using SagaEcommerce.Orchestrator.Saga;
using SagaEcommerce.Shared.Messages;

namespace SagaEcommerce.Orchestrator.Messaging;

public static class OrchestratorMessageDispatcher
{
    public static async Task DispatchAsync(IServiceProvider services, string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var messageType = doc.RootElement.GetProperty("messageType").GetString()
            ?? throw new InvalidOperationException("messageType missing");

        var message = (IMessage)MessageSerializer.DeserializeByType(json, messageType);
        var orchestrator = services.GetRequiredService<SagaOrchestratorService>();
        await orchestrator.HandleMessageAsync(message);
    }
}
