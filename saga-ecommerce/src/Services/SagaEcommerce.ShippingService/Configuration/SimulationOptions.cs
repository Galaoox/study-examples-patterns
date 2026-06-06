namespace SagaEcommerce.ShippingService.Configuration;

public sealed class SimulationOptions
{
    public const string SectionName = "Simulation";
    public bool FailShipment { get; set; }
}
