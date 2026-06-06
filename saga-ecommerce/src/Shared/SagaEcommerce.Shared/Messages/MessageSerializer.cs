using System.Text.Json;
using System.Text.Json.Serialization;

namespace SagaEcommerce.Shared.Messages;

public static class MessageSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize<T>(T message) where T : IMessage =>
        JsonSerializer.Serialize(message, Options);

    public static T Deserialize<T>(string json) where T : IMessage =>
        JsonSerializer.Deserialize<T>(json, Options)
        ?? throw new InvalidOperationException($"Could not deserialize {typeof(T).Name}");

    public static object DeserializeByType(string json, string messageType)
    {
        var type = MessageTypeRegistry.Resolve(messageType)
            ?? throw new InvalidOperationException($"Unknown message type: {messageType}");
        return JsonSerializer.Deserialize(json, type, Options)
            ?? throw new InvalidOperationException($"Could not deserialize {messageType}");
    }
}
