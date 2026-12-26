using GreenArt.BusinessAI.Api.Features.Subscriptions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using GreenArt.BusinessAI.Api.Data;
using GreenArt.BusinessAI.Api.Features.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

public partial class IdentityTests
{
    private const string Root = "/api/v1/business/";
    private const string Login = Root + "development/session";
    private const string Orgs = Root + "organizations";
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task ProductionRejectsDevelopment()
    {
        using var server = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseEnvironment("Production").UseSetting("DevelopmentIdentity:Enabled", "true"));
        using var client = server.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        Assert.False(DevelopmentSubscriptions.Allowed(server.Services.GetRequiredService<Microsoft.Extensions.Hosting.IHostEnvironment>(), server.Services.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>(), null));
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Login, new Credential("invalid"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Root + "me")).StatusCode);
    }

    [Fact]
    public async Task DisabledDevelopmentRejectsLocalSignIn()
    {
        using var server = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseEnvironment("Development").UseSetting("DevelopmentIdentity:Enabled", "false"));
        using var client = server.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(Login, new Credential("invalid"))).StatusCode);
        client.DefaultRequestHeaders.Add("X-User-Id", Guid.NewGuid().ToString());
        var result = await client.GetAsync(Orgs);
        Assert.Equal(HttpStatusCode.Unauthorized, result.StatusCode);
        Assert.Equal("application/problem+json", result.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task TenantLifecycle()
    {
        var cs = Environment.GetEnvironmentVariable("GREENART_TEST_DB");
        var target = new NpgsqlConnectionStringBuilder(cs);
        Assert.Equal("greenart_business_ai_tests", target.Database);
        Assert.Equal("greenart_test", target.Username);
        Assert.Equal("127.0.0.1", target.Host);
        Assert.Equal(55433, target.Port);
        var clock = new Clock();
        using var server = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseEnvironment("Development").UseSetting("ConnectionStrings:Business", cs)
             .ConfigureServices(s => s.AddSingleton<TimeProvider>(clock)));
        server.UseKestrel();
        using var a = server.CreateClient();
        using var b = server.CreateClient();
        using var c = server.CreateClient();
        using var scope = server.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessDbContext>();
        Assert.Equal(target.Database, db.Database.GetDbConnection().Database);
        var files = new List<string>();
        async Task<Guid> SignIn(HttpClient client)
        {
            var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var user = new BusinessUser { DisplayName = "Test", ExternalIdentityProvider = "local-development", ExternalUserId = Guid.NewGuid().ToString() };
            db.BusinessUsers.Add(user);
            await db.SaveChangesAsync();
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GreenArtBusinessAI", "identities", target.Database!);
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))));
            files.Add(file);
            await File.WriteAllTextAsync(file, user.ExternalUserId);
            var login = await client.PostAsJsonAsync(Login, new Credential(key));
            login.EnsureSuccessStatusCode();
            client.DefaultRequestHeaders.Authorization = new("Bearer", (await login.Content.ReadFromJsonAsync<Session>())!.Token);
            var profile = await client.GetFromJsonAsync<JsonElement>(Root + "me");
            Assert.Equal(user.Id, profile.GetProperty("user").GetProperty("id").GetGuid());
            return user.Id;
        }
        async Task<string> Create(HttpClient client)
        {
            var response = await client.PostAsJsonAsync(Orgs, new { name = "Team", businessType = "IndividualAgent" });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var item = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Owner", item.GetProperty("role").GetString());
            return Orgs + "/" + item.GetProperty("id").GetGuid();
        }
        try
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await a.GetAsync(Root + "me")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await a.PostAsJsonAsync(Login, new Credential("invalid"))).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await a.GetAsync(Root + "subscription-plans")).StatusCode);
            var owner = await SignIn(a);
            Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Orgs, new { name = " ", businessType = "Other" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await a.PostAsJsonAsync(Orgs, new { name = "Test", businessType = "Unknown" })).StatusCode);
            var manager = await SignIn(b);
            var sales = await SignIn(c);
            var one = await Create(a);
            var two = await Create(b);
            var team = one + "/members";
            Assert.Single((await a.GetFromJsonAsync<JsonElement[]>(Orgs))!);
            Assert.Empty((await c.GetFromJsonAsync<JsonElement[]>(Orgs))!);
            Assert.Equal(HttpStatusCode.Forbidden, (await a.GetAsync(two)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync(one)).StatusCode);
            var add = new { userId = manager, role = "Manager" };
            var orgId = Guid.Parse(one.Split('/').Last());
            var sub = one + "/subscription";
            var access = one + "/entitlements";
            var none = await a.GetFromJsonAsync<JsonElement>(sub);
            Assert.Equal("NoSubscription", none.GetProperty("status").GetString());
            Assert.Equal(1, none.GetProperty("seatsUsed").GetInt32());
            var blocked = await a.PostAsJsonAsync(team, add);
            Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
            Assert.Equal("SUBSCRIPTION_REQUIRED", (await blocked.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
            Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync(access)).StatusCode);
            Assert.False((await a.PostAsJsonAsync(sub, new { status = "Active" })).IsSuccessStatusCode);
            var grant = await SubscriptionTests.Grant(db, orgId, 3, clock.Now.UtcDateTime);
            await SubscriptionTests.CheckUsage(server.Services, (await db.BusinessUsers.FindAsync(owner))!, orgId);
            Assert.Equal(2, await db.FeatureUsageEvents.CountAsync(x => x.OrganizationId == orgId));
            Assert.Equal("Active", (await a.GetFromJsonAsync<JsonElement>(sub)).GetProperty("status").GetString());
            Assert.Equal("NoSubscription", (await b.GetFromJsonAsync<JsonElement>(two + "/entitlements")).GetProperty("status").GetString());
            (await a.GetAsync(sub + "/usage")).EnsureSuccessStatusCode();
            (await a.GetAsync(sub + "/history")).EnsureSuccessStatusCode();
            (await a.GetAsync(Root + "subscription-plans/" + grant.SubscriptionPlanId)).EnsureSuccessStatusCode();
            (await a.PostAsJsonAsync(team, add)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Conflict, (await a.PostAsJsonAsync(team, add)).StatusCode);
            using var d = server.CreateClient();
            var extra = await SignIn(d);
            Task<HttpResponseMessage> Add(Guid id) => a.PostAsJsonAsync(team, new { userId = id, role = "SalesRepresentative" });
            var race = await Task.WhenAll(Add(sales), Add(extra));
            Assert.Single(race, r => r.IsSuccessStatusCode);
            var refused = Assert.Single(race, r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.Equal("SEAT_LIMIT_REACHED", (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
            if (!race[0].IsSuccessStatusCode)
            {
                var added = (await a.GetFromJsonAsync<JsonElement[]>(team))!.Single(x => x.GetProperty("userId").GetGuid() == extra);
                (await a.DeleteAsync(team + "/" + added.GetProperty("id").GetGuid())).EnsureSuccessStatusCode();
                (await Add(sales)).EnsureSuccessStatusCode();
            }
            Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync(sub + "/history")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(sub)).StatusCode);
            var features = (await c.GetFromJsonAsync<JsonElement>(access)).GetProperty("features").EnumerateArray();
            Assert.Equal("INSUFFICIENT_ROLE", features.Single(x => x.GetProperty("featureKey").GetString() == "META_ADS").GetProperty("denial").GetString());
            Lifecycle.Transition(grant, "suspend", clock.Now.UtcDateTime);
            await db.SaveChangesAsync();
            Assert.Equal("Suspended", (await a.GetFromJsonAsync<JsonElement>(sub)).GetProperty("status").GetString());
            Lifecycle.Transition(grant, "resume", clock.Now.UtcDateTime);
            await db.SaveChangesAsync();
            Assert.Equal(2, (await b.GetFromJsonAsync<JsonElement[]>(Orgs))!.Length);
            (await b.GetAsync(one)).EnsureSuccessStatusCode();
            (await b.GetAsync(two)).EnsureSuccessStatusCode();
            var list = (await b.GetFromJsonAsync<JsonElement[]>(team))!;
            Guid Id(Guid u) => list.Single(m => m.GetProperty("userId").GetGuid() == u).GetProperty("id").GetGuid();
            string Link(Guid u) => team + "/" + Id(u);
            var edit = new { name = "Revised", businessType = "Other" };
            Assert.Equal(HttpStatusCode.Forbidden, (await b.PatchAsJsonAsync(one, edit)).StatusCode);
            (await a.PatchAsJsonAsync(one, edit)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(team)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PatchAsJsonAsync(one, edit)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await b.PostAsJsonAsync(team, add)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.DeleteAsync(Link(owner))).StatusCode);
            var promote = new { role = "Owner" };
            Assert.Equal(HttpStatusCode.Forbidden, (await b.PatchAsJsonAsync(Link(manager), promote)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync(two + "/members/" + Id(owner))).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await a.DeleteAsync(Link(owner))).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, (await a.PatchAsJsonAsync(Link(owner), new { role = "Manager" })).StatusCode);
            (await a.DeleteAsync(Link(sales))).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(one)).StatusCode);
            Assert.Empty((await c.GetFromJsonAsync<JsonElement[]>(Orgs))!);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(access)).StatusCode);
            Lifecycle.Transition(grant, "cancel", clock.Now.UtcDateTime);
            await db.SaveChangesAsync();
            var small = await SubscriptionTests.Grant(db, orgId, 1, clock.Now.UtcDateTime);
            Assert.Equal("ORGANIZATION_OVER_LIMIT", (await a.GetFromJsonAsync<JsonElement>(sub)).GetProperty("seatDenial").GetString());
            Assert.Equal(HttpStatusCode.Conflict, (await a.PatchAsJsonAsync(Link(sales), new { isActive = true })).StatusCode);
            clock.Now = clock.Now.AddMinutes(1);
            Lifecycle.Transition(small, "expire", clock.Now.UtcDateTime);
            await db.SaveChangesAsync();
            Assert.Equal("Expired", (await a.GetFromJsonAsync<JsonElement>(sub)).GetProperty("status").GetString());
            await SubscriptionTests.Grant(db, orgId, 3, clock.Now.UtcDateTime);
            (await a.PatchAsJsonAsync(Link(sales), new { isActive = true })).EnsureSuccessStatusCode();
            (await c.GetAsync(one)).EnsureSuccessStatusCode();
            (await a.PatchAsJsonAsync(Link(manager), promote)).EnsureSuccessStatusCode();
            var results = await Task.WhenAll(a.DeleteAsync(Link(owner)), b.DeleteAsync(Link(manager)));
            Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.Single(results, r => r.IsSuccessStatusCode);
            var org = await db.Organizations.FindAsync(Guid.Parse(two.Split('/').Last()));
            org!.IsActive = false;
            (await db.BusinessUsers.FindAsync(sales))!.IsActive = false;
            await db.SaveChangesAsync();
            Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync(two + "/entitlements")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync(two)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(Root + "me")).StatusCode);
            (await a.DeleteAsync(Login)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Unauthorized, (await a.GetAsync(Root + "me")).StatusCode);
            clock.Now = clock.Now.AddHours(1);
            Assert.Equal(HttpStatusCode.Unauthorized, (await b.GetAsync(Root + "me")).StatusCode);
        }
        finally { foreach (var file in files) File.Delete(file); }
    }
}
