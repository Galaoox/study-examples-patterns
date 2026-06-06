namespace SagaEcommerce.OrderService.Configuration;

public sealed class SimulationOptions
{
    public const string SectionName = "Simulation";
    public bool FailOrderCreation { get; set; }
}
