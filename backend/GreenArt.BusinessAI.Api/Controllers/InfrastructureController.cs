using GreenArt.BusinessAI.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreenArt.BusinessAI.Api.Controllers;

public record HealthResponse(string Status);
public record BusinessInfoResponse(string ApplicationName, string ApiVersion, string Status);

[ApiController]
public sealed class InfrastructureController(ILogger<InfrastructureController> logger) : ControllerBase
{
    [HttpGet("/health/live")]
    [ProducesResponseType<HealthResponse>(200)]
    public HealthResponse Live() => new("Healthy");

    [HttpGet("/api/v1/business/info")]
    [ProducesResponseType<BusinessInfoResponse>(200)]
    public BusinessInfoResponse Info() => new("GreenArt Business AI", "v1", "Running");

    [HttpGet("/health/ready")]
    [ProducesResponseType<HealthResponse>(200)]
    [ProducesResponseType<ProblemDetails>(503)]
    public async Task<IActionResult> Ready([FromServices] BusinessDbContext db, CancellationToken cancellation)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(TimeSpan.FromSeconds(4));
        try
        {
            if (await db.Database.CanConnectAsync(timeout.Token))
                return Ok(new HealthResponse("Ready"));
        }
        catch (Exception ex) when (!cancellation.IsCancellationRequested &&
            ex is OperationCanceledException or ArgumentException or InvalidOperationException or System.Data.Common.DbException)
        {
            // Never send database error text or connection details to callers or logs.
        }
        cancellation.ThrowIfCancellationRequested();
        logger.LogWarning("Database unavailable. Trace {TraceId}", HttpContext.TraceIdentifier);
        return Problem(statusCode: 503, title: "Service unavailable");
    }
}
