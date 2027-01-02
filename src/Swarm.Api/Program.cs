using Swarm.Api;
using Swarm.Core.Models;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService();
ApiServiceFactory services = ApiServiceFactory.Create(
    envPath: builder.Configuration["EnvFile"]
);
builder.Services.AddSingleton(services);

WebApplication app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapGet("/tools", (ApiServiceFactory factory) =>
{
    IEnumerable<object> list = factory.Tools.Select(t => new
    {
        name = t.Name,
        description = t.Description,
        requiresSafetyCheck = t.RequiresSafetyCheck
    });
    return Results.Ok(list);
});

app.MapPost("/run", async (
    AgentRunRequest request,
    ApiServiceFactory factory,
    CancellationToken ct
) =>
{
    AgentRunResult result = await factory.Agent.RunAsync(request, ct);
    return result.Success
        ? Results.Ok(result)
        : Results.BadRequest(result);
});

app.MapPost("/batch", async (
    BatchRunRequest request,
    ApiServiceFactory factory,
    CancellationToken ct
) =>
{
    BatchRunResult result = await factory.BatchRunner.RunAsync(request, ct);
    return Results.Ok(result);
});

app.Run();
