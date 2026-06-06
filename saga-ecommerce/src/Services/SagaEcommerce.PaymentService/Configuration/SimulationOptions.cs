namespace SagaEcommerce.PaymentService.Configuration;

public sealed class SimulationOptions
{
    public const string SectionName = "Simulation";
    public bool FailPayment { get; set; }
}
