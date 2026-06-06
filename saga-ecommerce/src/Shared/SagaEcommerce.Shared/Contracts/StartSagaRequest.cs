namespace SagaEcommerce.Shared.Contracts;

public sealed record StartSagaRequest(
    string CustomerEmail,
    string ProductSku,
    int Quantity,
    decimal UnitPrice,
    string ShippingAddress);
