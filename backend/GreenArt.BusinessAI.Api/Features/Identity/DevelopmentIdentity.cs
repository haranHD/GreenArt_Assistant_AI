using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using GreenArt.BusinessAI.Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace GreenArt.BusinessAI.Api.Features.Identity;

public record Credential(string? Key);
public record Session(string Token, DateTimeOffset ExpiresAt);
public record ExternalIdentity(string Provider, string Subject);

public sealed class DevelopmentIdentity(IHostEnvironment environment, IConfiguration config, TimeProvider clock)
{
    private const string Provider = "local-development";
    private readonly ConcurrentDictionary<string, (string Subject, DateTimeOffset Expires)> sessions = new();
    public bool Enabled => environment.IsDevelopment() && config.GetValue<bool>("DevelopmentIdentity:Enabled");
    private string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GreenArtBusinessAI", "identities", new NpgsqlConnectionStringBuilder(config.GetConnectionString("Business")).Database!);
    private static string RandomKey() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private static string Digest(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    public bool Local(HttpContext ctx) => Enabled && ctx.Connection.RemoteIpAddress is { } ip &&
        IPAddress.IsLoopback(ip) && ctx.Connection.LocalIpAddress is { } local && IPAddress.IsLoopback(local)
        && !ctx.Request.Headers.ContainsKey("Forwarded") && !ctx.Request.Headers.Keys.Any(k => k.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase));

    public async Task Provision(BusinessDbContext db, string name)
    {
        var target = new NpgsqlConnectionStringBuilder(config.GetConnectionString("Business"));
        if (!Enabled || target.Host != "127.0.0.1" || target.Port != 55433 ||
            target.Database is not ("greenart_business_ai" or "greenart_business_ai_tests") ||
            name.Trim().Length is < 1 or > 150)
            throw new InvalidOperationException("Check development mode, target and display name.");
        var subject = Guid.NewGuid().ToString();
        var key = RandomKey();
        Directory.CreateDirectory(DirectoryPath);
        var file = Path.Combine(DirectoryPath, Digest(key));
        await File.WriteAllTextAsync(file, subject);
        try
        {
            db.BusinessUsers.Add(new BusinessUser { ExternalIdentityProvider = Provider,
                ExternalUserId = subject, DisplayName = name.Trim() });
            await db.SaveChangesAsync();
        }
        catch { File.Delete(file); throw; }
        Console.WriteLine($"One-time display. Store this development credential privately: {key}");
    }

    public async Task<Session?> SignIn(string? key, BusinessDbContext db, CancellationToken ct)
    {
        if (!Enabled || key?.Length != 64) return null;
        var path = Path.Combine(DirectoryPath, Digest(key));
        if (!File.Exists(path)) return null;
        var subject = await File.ReadAllTextAsync(path, ct);
        if (!await db.BusinessUsers.AnyAsync(u => u.ExternalIdentityProvider == Provider &&
            u.ExternalUserId == subject && u.IsActive, ct)) return null;
        var now = clock.GetUtcNow();
        foreach (var item in sessions)
            if (item.Value.Expires <= now) sessions.TryRemove(item.Key, out _);
        var session = new Session(RandomKey(), now.AddMinutes(30));
        sessions[Digest(session.Token)] = (subject, session.ExpiresAt);
        return session;
    }

    public ExternalIdentity? Resolve(string token)
    {
        if (!Enabled || !sessions.TryGetValue(Digest(token), out var entry) || entry.Expires <= clock.GetUtcNow())
            return null;
        return new(Provider, entry.Subject);
    }
    public void Revoke(string token) => sessions.TryRemove(Digest(token), out _);
}

public sealed class LocalHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder, DevelopmentIdentity development)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!development.Local(Context) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            || development.Resolve(header[7..]) is not { } identity)
            return Task.FromResult(AuthenticateResult.NoResult());
        var claims = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, identity.Subject),
            new Claim("provider", identity.Provider)], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new(new ClaimsPrincipal(claims), Scheme.Name)));
    }
}
