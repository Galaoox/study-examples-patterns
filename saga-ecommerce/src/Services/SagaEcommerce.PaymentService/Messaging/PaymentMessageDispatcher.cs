using SagaEcommerce.PaymentService.Handlers;
using SagaEcommerce.Shared.Messages;
using SagaEcommerce.Shared.Messages.Commands;

namespace SagaEcommerce.PaymentService.Messaging;

public static class PaymentMessageDispatcher
{
    public static async Task DispatchAsync(IServiceProvider services, string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var messageType = doc.RootElement.GetProperty("messageType").GetString()
            ?? throw new InvalidOperationException("messageType missing");

        var handler = services.GetRequiredService<PaymentCommandHandler>();
        var message = MessageSerializer.DeserializeByType(json, messageType);

        switch (message)
        {
            case ProcessPaymentCommand cmd:
                await handler.HandleProcessAsync(cmd, CancellationToken.None);
                break;
            case RefundPaymentCommand cmd:
                await handler.HandleRefundAsync(cmd, CancellationToken.None);
                break;
        }
    }
}
