namespace SagaEcommerce.InventoryService.Configuration;

public sealed class SimulationOptions
{
    public const string SectionName = "Simulation";
    public bool FailReservation { get; set; }
}
