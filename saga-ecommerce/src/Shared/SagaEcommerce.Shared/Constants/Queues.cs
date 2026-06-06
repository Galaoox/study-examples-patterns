namespace SagaEcommerce.Shared.Constants;

public static class Queues
{
    public const string OrderCommands = "order-service.commands";
    public const string PaymentCommands = "payment-service.commands";
    public const string InventoryCommands = "inventory-service.commands";
    public const string ShippingCommands = "shipping-service.commands";
    public const string OrchestratorEvents = "orchestrator.events";
}
