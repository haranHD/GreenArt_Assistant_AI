using System.Net;
using System.Net.Http.Json;
using GreenArt.BusinessAI.Api.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class InfrastructureEndpointTests : IDisposable
{
    private readonly WebApplicationFactory<Program> factory =
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:Business",
                "Host=127.0.0.1;Port=1;Database=unavailable;Timeout=1");
            builder.ConfigureServices(services =>
                services.AddControllers().AddApplicationPart(typeof(FailureController).Assembly));
        });

    [Fact]
    public async Task StartsWithoutDatabase()
    {
        using var client = factory.CreateClient();
        Assert.Equal("Healthy", (await client.GetFromJsonAsync<HealthResponse>("/health/live"))?.Status);
        Assert.Equal(new BusinessInfoResponse("GreenArt Business AI", "v1", "Running"),
            await client.GetFromJsonAsync<BusinessInfoResponse>("/api/v1/business/info"));
    }

    [Theory]
    [InlineData("/health/ready", 503)]
    [InlineData("/missing", 404)]
    [InlineData("/test-failure", 500)]
    public async Task SanitizedErrors(string path, int expected)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(path);
        Assert.Equal(expected, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(expected, problem!.Status);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
        Assert.DoesNotContain("private detail", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ProductionHidesSwagger()
    {
        using var production = factory.WithWebHostBuilder(b => b.UseEnvironment("Production"));
        using var client = production.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }

    public void Dispose() => factory.Dispose();
}

[ApiController]
public class FailureController : ControllerBase
{
    [HttpGet("/test-failure")]
    public IActionResult Fail() => throw new InvalidOperationException("private detail");
}
