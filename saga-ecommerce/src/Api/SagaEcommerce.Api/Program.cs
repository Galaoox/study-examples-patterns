using System.Net.Http.Json;
using SagaEcommerce.Shared.Contracts;

var builder = WebApplication.CreateBuilder(args);

var orchestratorBaseUrl = builder.Configuration["Orchestrator:BaseUrl"] ?? "http://localhost:5101";

builder.Services.AddHttpClient("orchestrator", client =>
{
    client.BaseAddress = new Uri(orchestratorBaseUrl);
});

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "api-gateway" }));

app.MapPost("/api/orders", async (StartSagaRequest request, IHttpClientFactory httpFactory, CancellationToken ct) =>
{
    var client = httpFactory.CreateClient("orchestrator");
    var response = await client.PostAsJsonAsync("/api/sagas", request, ct);

    if (!response.IsSuccessStatusCode)
    {
        var body = await response.Content.ReadAsStringAsync(ct);
        return Results.Problem($"Orchestrator error: {body}", statusCode: (int)response.StatusCode);
    }

    var saga = await response.Content.ReadFromJsonAsync<SagaStateResponse>(ct);
    return Results.Accepted($"/api/orders/{saga!.SagaId}", saga);
});

app.MapGet("/api/orders/{sagaId:guid}", async (Guid sagaId, IHttpClientFactory httpFactory, CancellationToken ct) =>
{
    var client = httpFactory.CreateClient("orchestrator");
    var response = await client.GetAsync($"/api/sagas/{sagaId}", ct);

    if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        return Results.NotFound();

    response.EnsureSuccessStatusCode();
    var saga = await response.Content.ReadFromJsonAsync<SagaStateResponse>(ct);
    return Results.Ok(saga);
});

app.Run();
