namespace SagaEcommerce.Shared.Saga;

public enum SagaStatus
{
    Started = 0,
    OrderCreated = 1,
    PaymentProcessed = 2,
    StockReserved = 3,
    ShipmentArranged = 4,
    Completed = 5,
    Compensating = 6,
    Failed = 7
}
