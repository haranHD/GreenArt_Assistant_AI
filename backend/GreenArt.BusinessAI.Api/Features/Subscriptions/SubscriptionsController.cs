using GreenArt.BusinessAI.Api.Data;
using GreenArt.BusinessAI.Api.Features.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreenArt.BusinessAI.Api.Features.Subscriptions;

[ApiController]
[Route("api/v1/business")]
public sealed class SubscriptionsController(BusinessDbContext db,OrganizationContext scope,
    Entitlements service,TimeProvider clock):ControllerBase
{
    private const string Org="organizations/{organizationId:guid}/";
    private IQueryable<Plan> Catalog => db.SubscriptionPlans.AsNoTracking()
        .Where(p=>p.IsActive && p.PublishedAt!=null).Include(p=>p.Features);

    [HttpGet("subscription-plans"),Authorize(Policies.User)]
    public Task<List<Plan>> Plans(CancellationToken ct)=>Catalog.OrderBy(p=>p.Name).ToListAsync(ct);

    [HttpGet("subscription-plans/{planId:guid}"),Authorize(Policies.User)]
    public async Task<ActionResult<Plan>> Details(Guid planId,CancellationToken ct)=>
        await Catalog.SingleOrDefaultAsync(p=>p.Id==planId,ct) is {} plan ? Ok(plan):NotFound();

    private Task<AccessSummary> Read(CancellationToken ct)=>
        service.Summary(scope.Membership.OrganizationId,scope.Membership.Role,ct);

    [HttpGet(Org+"subscription"),Authorize(Policies.Owner)]
    public Task<AccessSummary> Subscription(Guid organizationId,CancellationToken ct)=>Read(ct);

    [HttpGet(Org+"entitlements"),Authorize(Policies.Member)]
    public async Task<IActionResult> Access(Guid organizationId,CancellationToken ct)
    {
        var a=await Read(ct);
        return Ok(new {a.OrganizationId,a.Status,a.ServerTime,a.ExpiresAt,
            features=a.Features.Select(f=>new {f.FeatureKey,f.Included,f.Denial})});
    }

    [HttpGet(Org+"subscription/usage"),Authorize(Policies.Owner)]
    public async Task<IActionResult> Usage(Guid organizationId,CancellationToken ct)
    {
        var a=await Read(ct);
        return Ok(new {a.OrganizationId,a.SeatsUsed,a.SeatLimit,a.SeatDenial,a.Features});
    }

    [HttpGet(Org+"subscription/history"),Authorize(Policies.Owner)]
    public async Task<IActionResult> History(Guid organizationId,CancellationToken ct)
    {
        var now=clock.GetUtcNow().UtcDateTime;
        var rows=await service.History(scope.Membership.OrganizationId).Include(s=>s.Plan)
            .OrderByDescending(s=>s.CreatedAt).ToListAsync(ct);
        return Ok(rows.Select(s=>new {s.Id,s.GrantSource,s.Plan.Code,s.Plan.Name,s.Plan.Version,s.Plan.PriceMinorUnits,
            s.Plan.Currency,status=s.Effective(now),s.StartsAt,s.ExpiresAt,s.ActivatedAt,s.CancelledAt,s.SuspendedAt}));
    }
}
