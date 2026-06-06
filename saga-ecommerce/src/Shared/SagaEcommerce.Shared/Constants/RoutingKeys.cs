namespace SagaEcommerce.Shared.Constants;

public static class RoutingKeys
{
    // Commands
    public const string CreateOrder = "commands.order.create";
    public const string CancelOrder = "commands.order.cancel";
    public const string ProcessPayment = "commands.payment.process";
    public const string RefundPayment = "commands.payment.refund";
    public const string ReserveStock = "commands.inventory.reserve";
    public const string ReleaseStock = "commands.inventory.release";
    public const string ArrangeShipment = "commands.shipping.arrange";
    public const string CancelShipment = "commands.shipping.cancel";

    // Events
    public const string OrderCreated = "events.order.created";
    public const string OrderCreationFailed = "events.order.creation_failed";
    public const string OrderCancelled = "events.order.cancelled";
    public const string PaymentProcessed = "events.payment.processed";
    public const string PaymentFailed = "events.payment.failed";
    public const string PaymentRefunded = "events.payment.refunded";
    public const string StockReserved = "events.inventory.reserved";
    public const string StockReservationFailed = "events.inventory.reservation_failed";
    public const string StockReleased = "events.inventory.released";
    public const string ShipmentArranged = "events.shipping.arranged";
    public const string ShipmentFailed = "events.shipping.failed";
    public const string ShipmentCancelled = "events.shipping.cancelled";

    public const string CommandsAll = "commands.#";
    public const string EventsAll = "events.#";
}
