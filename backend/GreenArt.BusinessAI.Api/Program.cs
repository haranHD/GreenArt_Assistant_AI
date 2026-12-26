using GreenArt.BusinessAI.Api.Features.Subscriptions;
using GreenArt.BusinessAI.Api.Data;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using GreenArt.BusinessAI.Api.Features.Authorization;
using GreenArt.BusinessAI.Api.Features.Identity;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<DevelopmentIdentity>();
builder.Services.AddAuthentication("Local").AddScheme<AuthenticationSchemeOptions, LocalHandler>("Local", null);
builder.Services.AddAuthorization(Policies.Configure);
builder.Services.AddScoped<OrganizationContext>();
builder.Services.AddScoped<Entitlements>();
builder.Services.AddScoped<GreenArt.BusinessAI.Api.Features.Crm.CrmService>();
builder.Services.AddScoped<IAuthorizationHandler, AccessHandler>();
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddFixedWindowLimiter("sign-in", l => { l.Window = TimeSpan.FromMinutes(1); l.PermitLimit = 12; });
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
    options.SwaggerDoc("v1", new() { Title = "GreenArt Business AI API", Version = "v1" }));
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    var problem = context.ProblemDetails;
    problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    var scope = context.HttpContext.RequestServices.GetRequiredService<OrganizationContext>();
    problem.Extensions.TryAdd("code", problem.Status switch
    {
        401 => "AUTHENTICATION_REQUIRED",
        403 => scope.Membership is null ? "ORGANIZATION_ACCESS_DENIED" : "INSUFFICIENT_ROLE",
        429 => "RATE_LIMITED",
        409 => "CONFLICT",
        400 => "INVALID_REQUEST",
        404 => "NOT_FOUND",
        503 => "SERVICE_UNAVAILABLE",
        _ => "REQUEST_FAILED"
    });
});

builder.Services.AddDbContext<BusinessDbContext>((services, options) =>
    options.UseNpgsql(services.GetRequiredService<IConfiguration>().GetConnectionString("Business")));
var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(origins.Where(origin => !origin.Contains('*')).ToArray())
        .WithMethods("GET", "POST", "PATCH", "DELETE").WithHeaders("Content-Type", "Authorization")));

var app = builder.Build();
var dev = app.Services.GetRequiredService<DevelopmentIdentity>();
if (args is ["subscriptions", .. var commands])
{
    using var scope = app.Services.CreateScope();
    try { await DevelopmentSubscriptions.Run(commands, scope.ServiceProvider); }
    catch (Exception ex)
    {
        Console.Error.WriteLine(ex is DbUpdateException { InnerException: Npgsql.PostgresException { SqlState: "23P01" } }
            ? "SUBSCRIPTION_PERIOD_CONFLICT" : "Command rejected. Check local authorization, inputs, target and transition.");
        Environment.ExitCode = 1;
    }
    return;
}
if (args is ["provision", var name])
{
    using var scope = app.Services.CreateScope();
    await dev.Provision(scope.ServiceProvider.GetRequiredService<BusinessDbContext>(), name);
    return;
}
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var status = error switch
    {
        BadHttpRequestException bad => bad.StatusCode,
        Npgsql.PostgresException { SqlState: "23505" } => 409,
        DbUpdateException { InnerException: Npgsql.PostgresException { SqlState: "23505" } } => 409,
        Npgsql.NpgsqlException { IsTransient: true } or TimeoutException => 503,
        _ => 500
    };
    app.Logger.LogError("API failure {ErrorType}. Trace {TraceId}",
        error?.GetType().Name, context.TraceIdentifier);
    if (error is DbUpdateException { InnerException: Npgsql.PostgresException { SqlState: "23P01" } })
        await Results.Problem(statusCode: 409, extensions: new Dictionary<string, object?> { ["code"] = "SUBSCRIPTION_PERIOD_CONFLICT" }).ExecuteAsync(context);
    else await Results.Problem(statusCode: status).ExecuteAsync(context);
}));
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseRouting();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/api/v1/business")) ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
if (dev.Enabled)
{
    const string path = "/api/v1/business/development/session";
    app.MapPost(path, async (Credential credential, HttpContext http, BusinessDbContext db, CancellationToken ct) =>
    {
        if (!dev.Local(http)) return Results.NotFound();
        var session = await dev.SignIn(credential.Key, db, ct);
        return session is null ? Results.Unauthorized() : Results.Ok(session);
    }).RequireRateLimiting("sign-in");
    app.MapDelete(path, (HttpContext http) =>
    {
        dev.Revoke(http.Request.Headers.Authorization.ToString()[7..]);
        return Results.NoContent();
    }).RequireAuthorization();
}
app.MapControllers();
app.Logger.LogInformation("Starting GreenArt Business AI API v1");
app.Run();

public partial class Program { }
