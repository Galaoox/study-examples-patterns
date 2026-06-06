using SagaEcommerce.Shared.Messages.Commands;
using SagaEcommerce.Shared.Messages.Events;

namespace SagaEcommerce.Shared.Messages;

public static class MessageTypeRegistry
{
    private static readonly Dictionary<string, Type> Types = new(StringComparer.Ordinal)
    {
        [nameof(CreateOrderCommand)] = typeof(CreateOrderCommand),
        [nameof(CancelOrderCommand)] = typeof(CancelOrderCommand),
        [nameof(ProcessPaymentCommand)] = typeof(ProcessPaymentCommand),
        [nameof(RefundPaymentCommand)] = typeof(RefundPaymentCommand),
        [nameof(ReserveStockCommand)] = typeof(ReserveStockCommand),
        [nameof(ReleaseStockCommand)] = typeof(ReleaseStockCommand),
        [nameof(ArrangeShipmentCommand)] = typeof(ArrangeShipmentCommand),
        [nameof(CancelShipmentCommand)] = typeof(CancelShipmentCommand),
        [nameof(OrderCreatedEvent)] = typeof(OrderCreatedEvent),
        [nameof(OrderCreationFailedEvent)] = typeof(OrderCreationFailedEvent),
        [nameof(OrderCancelledEvent)] = typeof(OrderCancelledEvent),
        [nameof(PaymentProcessedEvent)] = typeof(PaymentProcessedEvent),
        [nameof(PaymentFailedEvent)] = typeof(PaymentFailedEvent),
        [nameof(PaymentRefundedEvent)] = typeof(PaymentRefundedEvent),
        [nameof(StockReservedEvent)] = typeof(StockReservedEvent),
        [nameof(StockReservationFailedEvent)] = typeof(StockReservationFailedEvent),
        [nameof(StockReleasedEvent)] = typeof(StockReleasedEvent),
        [nameof(ShipmentArrangedEvent)] = typeof(ShipmentArrangedEvent),
        [nameof(ShipmentFailedEvent)] = typeof(ShipmentFailedEvent),
        [nameof(ShipmentCancelledEvent)] = typeof(ShipmentCancelledEvent),
    };

    public static Type? Resolve(string messageType) =>
        Types.TryGetValue(messageType, out var type) ? type : null;
}
