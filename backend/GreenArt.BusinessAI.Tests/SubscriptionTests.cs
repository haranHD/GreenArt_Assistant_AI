using GreenArt.BusinessAI.Api.Data;
using GreenArt.BusinessAI.Api.Features.Subscriptions;
using GreenArt.BusinessAI.Api.Features.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using Npgsql;
using Xunit;

public class SubscriptionTests
{
    public static Plan Draft(int seats, string? family = null, int version = 1) => new()
    {
        Code = Guid.NewGuid().ToString(),
        PackageKey = family ?? Guid.NewGuid().ToString(),
        Version = version,
        Name = "Fixture",
        Currency = "INR",
        PriceMinorUnits = 100,
        MaxTeamMembers = seats,
        Features = [
            new(){FeatureKey=Feature.CRM,IsEnabled=true},
            new(){FeatureKey=Feature.AI_ASSISTANT,IsEnabled=true,UsageLimit=1,UsagePeriod=Period.CalendarMonth},
            new(){FeatureKey=Feature.REPORTS,IsEnabled=true,UsageLimit=0,UsagePeriod=Period.SubscriptionTerm},
            new(){FeatureKey=Feature.META_ADS,IsEnabled=true}
        ]
    };

    public static async Task<Subscription> Grant(BusinessDbContext db, Guid org, int seats, DateTime now, string? family = null, int version = 1, int? crmLimit = null, bool includeCrm = true)
    {
        Assert.Equal("greenart_business_ai_tests", db.Database.GetDbConnection().Database);
        var plan = Draft(seats, family, version);
        if (crmLimit != null)
        {
            plan.Features[0] = new()
            {
                FeatureKey = Feature.CRM,
                IsEnabled = true,
                UsageLimit = crmLimit,
                UsagePeriod = Period.SubscriptionTerm
            };
        }
        if (!includeCrm)
            plan.Features.RemoveAll(x => x.FeatureKey == Feature.CRM);
        db.Add(plan);
        await db.SaveChangesAsync();
        plan.PublishedAt = now;
        plan.IsActive = true;
        var grant = new Subscription { OrganizationId = org, Plan = plan, GrantSource = "Development", CreatedAt = now };
        Lifecycle.Transition(grant, "activate", now);
        db.Add(grant);
        await db.SaveChangesAsync();
        return grant;
    }

    [Theory]
    [InlineData("2027-01-31", "2027-04-30")]
    [InlineData("2027-11-30", "2028-02-29")]
    [InlineData("2028-11-30", "2029-02-28")]
    public void Term(string date, string end)
    {
        var now = DateTimeOffset.Parse(date + "T12:00:00Z").UtcDateTime;
        var expires = DateTimeOffset.Parse(end + "T12:00:00Z").UtcDateTime;
        var plan = Draft(1);
        plan.PublishedAt = now;
        plan.IsActive = true;
        var s = new Subscription { OrganizationId = Guid.NewGuid(), GrantSource = "Development", Plan = plan };
        Assert.Equal(State.PendingActivation, s.Effective(now));
        Assert.Throws<InvalidOperationException>(() => Lifecycle.Transition(s, "resume", now));
        Lifecycle.Transition(s, "activate", now);
        Assert.Equal(expires, s.ExpiresAt);
        Assert.Equal(State.Active, s.Effective(expires.AddTicks(-1)));
        Lifecycle.Transition(s, "suspend", now);
        Assert.Equal(State.Suspended, s.Effective(now));
        Assert.Equal(State.Expired, s.Effective(expires));
        Lifecycle.Transition(s, "resume", now);
        Assert.Equal(State.Expired, s.Effective(expires));
        Assert.Throws<InvalidOperationException>(() => Lifecycle.Transition(s, "resume", expires));
        Lifecycle.Transition(s, "cancel", now);
        Assert.Equal(State.Cancelled, s.Effective(now));
        Assert.Throws<InvalidOperationException>(() => Lifecycle.Transition(s, "activate", now));
    }

    internal static async Task CheckUsage(IServiceProvider services, BusinessUser actor, Guid org)
    {
        async Task<string?> Spend(Guid operation, Feature key = Feature.AI_ASSISTANT)
        {
            using var request = services.CreateScope();
            var sp = request.ServiceProvider;
            var http = new DefaultHttpContext { RequestServices = sp };
            http.Request.RouteValues["organizationId"] = org;
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("provider",actor.ExternalIdentityProvider),
                new Claim(ClaimTypes.NameIdentifier,actor.ExternalUserId)], "test"));
            var auth = await sp.GetRequiredService<IAuthorizationService>().AuthorizeAsync(principal, http, Policies.Member);
            Assert.True(auth.Succeeded);
            return await sp.GetRequiredService<Entitlements>().Consume(sp.GetRequiredService<OrganizationContext>(), key, 1, operation, default);
        }
        var id = Guid.NewGuid();
        Assert.Null(await Spend(id, Feature.CRM));
        Assert.Null(await Spend(id, Feature.CRM));
        Assert.Equal("OPERATION_CONFLICT", await Spend(id));
        Assert.Equal("FEATURE_NOT_INCLUDED", await Spend(Guid.NewGuid(), Feature.OCR));
        Assert.Equal("USAGE_LIMIT_REACHED", await Spend(Guid.NewGuid(), Feature.REPORTS));
        var attempts = await Task.WhenAll(Spend(Guid.NewGuid()), Spend(Guid.NewGuid()));
        Assert.Single(attempts, x => x == null);
        Assert.Single(attempts, x => x == "USAGE_LIMIT_REACHED");
    }

    [Fact]
    public async Task DatabaseProtectsPurchasedTerms()
    {
        var target = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("GREENART_TEST_DB"));
        Assert.Equal("greenart_business_ai_tests", target.Database);
        Assert.Equal("greenart_test", target.Username);
        Assert.Equal("127.0.0.1", target.Host);
        Assert.Equal(55433, target.Port);
        await using var db = new BusinessDbContext(new DbContextOptionsBuilder<BusinessDbContext>().UseNpgsql(target.ConnectionString).Options);
        var org = new Organization { Name = "Test", BusinessType = BusinessType.Other };
        db.Add(org);
        var now = DateTime.UtcNow;
        var grant = await Grant(db, org.Id, 3, now);
        var planId = grant.Plan.Id;
        await Assert.ThrowsAsync<PostgresException>(() => db.SubscriptionPlans.Where(p => p.Id == planId)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.MaxTeamMembers, 7)));
        await Assert.ThrowsAsync<PostgresException>(() => db.PlanEntitlements.Where(b => b.SubscriptionPlanId == planId)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.IsEnabled, false)));
        var next = await Grant(db, org.Id, 1, now.AddMonths(3), grant.Plan.PackageKey, 2);
        Assert.Equal(3, grant.Plan.MaxTeamMembers);
        Assert.Equal(1, next.Plan.MaxTeamMembers);
        var overlap = new Subscription { OrganizationId = org.Id, Plan = grant.Plan, GrantSource = "Development" };
        Lifecycle.Transition(overlap, "activate", now);
        db.Add(overlap);
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal("23P01", Assert.IsType<PostgresException>(error.InnerException).SqlState);
        Assert.Equal(2, await db.Subscriptions.CountAsync(x => x.OrganizationId == org.Id));
    }
}
