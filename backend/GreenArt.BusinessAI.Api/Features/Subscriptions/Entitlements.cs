using GreenArt.BusinessAI.Api.Data;
using GreenArt.BusinessAI.Api.Features.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GreenArt.BusinessAI.Api.Features.Subscriptions;

public record Allowance(Feature FeatureKey, bool Included, string? Denial, long? Limit, long? Used,
    Period? Period, DateTime? PeriodStartsAt, DateTime? PeriodEndsAt);
public record AccessSummary(Guid OrganizationId, State Status, DateTime ServerTime, DateTime? StartsAt,
    DateTime? ExpiresAt, string? PlanName, string? GrantSource, int SeatsUsed, int? SeatLimit,
    string? SeatDenial, IReadOnlyList<Allowance> Features);

public sealed class Entitlements(BusinessDbContext db, TimeProvider clock, IHostEnvironment environment)
{
    public IQueryable<Subscription> History(Guid org) => db.Subscriptions.AsNoTracking()
        .Where(s => s.OrganizationId == org && (s.GrantSource == "Verified" ||
            (environment.IsDevelopment() && s.GrantSource == "Development")));

    private Task<Subscription?> Current(Guid org, DateTime now, CancellationToken ct) =>
        History(org).Include(s => s.Plan).ThenInclude(p => p.Features)
        .OrderByDescending(s => (s.Status == State.Active || s.Status == State.Suspended) && s.StartsAt <= now && s.ExpiresAt > now)
        .ThenByDescending(s => s.Status == State.PendingActivation || s.StartsAt > now && s.Status == State.Active)
        .ThenByDescending(s => s.CreatedAt).ThenByDescending(s => s.CancelledAt ?? s.ExpiresAt ?? s.UpdatedAt).ThenBy(s => s.Id).FirstOrDefaultAsync(ct);

    public static string? Reason(State status) => status switch
    {
        State.Active => null,
        State.PendingActivation => "SUBSCRIPTION_PENDING",
        State.Suspended => "SUBSCRIPTION_SUSPENDED",
        State.Cancelled => "SUBSCRIPTION_CANCELLED",
        State.Expired => "SUBSCRIPTION_EXPIRED",
        _ => "SUBSCRIPTION_REQUIRED"
    };

    private static string? SeatError(State status, int used, int? limit) =>
        Reason(status) ?? (used > limit ? "ORGANIZATION_OVER_LIMIT" : used == limit ? "SEAT_LIMIT_REACHED" : null);

    private Task<int> Seats(Guid org, CancellationToken ct) =>
        db.OrganizationMembers.CountAsync(m => m.OrganizationId == org && m.IsActive, ct);

    // Called only after the membership writer locks the organization.
    public async Task<string?> SeatDenial(Guid org, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var s = await Current(org, now, ct);
        return SeatError(s?.Effective(now) ?? State.NoSubscription, await Seats(org, ct), s?.Plan.MaxTeamMembers);
    }

    public static bool Permitted(Role role, Feature feature) => role switch
    {
        Role.Owner or Role.Manager => true,
        Role.SalesRepresentative => feature is Feature.AI_ASSISTANT or Feature.CRM or Feature.LEAD_MANAGEMENT,
        _ => false
    };

    private static (DateTime Start, DateTime End) Window(Subscription s, Period? period, DateTime now)
    {
        var start = s.StartsAt!.Value;
        var end = s.ExpiresAt!.Value;
        if (period == Period.CalendarMonth)
        {
            var month = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            if (month > start)
                start = month;
            if (month.AddMonths(1) < end)
                end = month.AddMonths(1);
        }
        return (start, end);
    }

    private async Task<Allowance> Evaluate(Guid org, Role role, Subscription? s, Feature feature, DateTime now, CancellationToken ct)
    {
        var benefit = s?.Plan.Features.SingleOrDefault(b => b.FeatureKey == feature && b.IsEnabled);
        var denial = !Permitted(role, feature) ? "INSUFFICIENT_ROLE" : Reason(s?.Effective(now) ?? State.NoSubscription)
            ?? (benefit == null ? "FEATURE_NOT_INCLUDED" : null);
        if (denial != null || s == null || benefit == null)
            return new(feature, benefit != null && Permitted(role, feature), denial, null, null, null, null, null);
        var (start, end) = Window(s, benefit.UsagePeriod, now);
        var used = await db.FeatureUsageEvents.Where(e => e.OrganizationId == org && e.SubscriptionId == s.Id
            && e.FeatureKey == feature && e.PeriodStartsAt == start).SumAsync(e => e.Quantity, ct);
        return new(feature, true, used >= benefit.UsageLimit ? "USAGE_LIMIT_REACHED" : null, benefit.UsageLimit, used,
            benefit.UsagePeriod, start, end);
    }

    public async Task<AccessSummary> Summary(Guid org, Role role, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var s = await Current(org, now, ct);
        var status = s?.Effective(now) ?? State.NoSubscription;
        var used = await Seats(org, ct);
        var limit = status == State.Active ? s?.Plan.MaxTeamMembers : null;
        List<Allowance> features = [];
        foreach (var feature in Enum.GetValues<Feature>())
            features.Add(await Evaluate(org, role, s, feature, now, ct));
        return new(org, status, now, s?.StartsAt, s?.ExpiresAt, s?.Plan.Name, s?.GrantSource, used, limit, SeatError(status, used, limit), features);
    }

    public async Task<string?> CrmDenial(OrganizationMember member, bool write, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var current = await Current(member.OrganizationId, now, ct);
        var access = await Evaluate(member.OrganizationId, member.Role, current, Feature.CRM, now, ct);
        if (access.Denial == "SUBSCRIPTION_EXPIRED" && access.Included)
            return write ? "CRM_READ_ONLY" : null;
        return access.Denial == "USAGE_LIMIT_REACHED" ? null : access.Denial;
    }
    // Internal only. Call after operation-specific role and resource authorization.
    public async Task<string?> Consume(OrganizationContext scope, Feature feature, long quantity, Guid operation, CancellationToken ct)
    {
        if (quantity <= 0 || operation == Guid.Empty)
            throw new ArgumentException("Invalid operation.");
        var org = scope.Membership.OrganizationId;
        await using var tx = db.Database.CurrentTransaction == null ? await db.Database.BeginTransactionAsync(ct) : null;
        await db.LockOrganization(org, ct);
        var member = await scope.Accessible.SingleOrDefaultAsync(m => m.OrganizationId == org, ct);
        if (member == null)
            return "ORGANIZATION_ACCESS_DENIED";
        if (!Permitted(member.Role, feature))
            return "INSUFFICIENT_ROLE";
        var now = clock.GetUtcNow().UtcDateTime;
        var s = await Current(org, now, ct);
        var access = await Evaluate(org, member.Role, s, feature, now, ct);
        if (access.Denial is not (null or "USAGE_LIMIT_REACHED"))
            return access.Denial;
        var previous = await db.FeatureUsageEvents.SingleOrDefaultAsync(e => e.OrganizationId == org && e.OperationId == operation, ct);
        if (previous != null)
            return previous.FeatureKey == feature && previous.Quantity == quantity && previous.SubscriptionId == s!.Id
            ? null : "OPERATION_CONFLICT";
        if (quantity > access.Limit - access.Used)
            return "USAGE_LIMIT_REACHED";
        db.FeatureUsageEvents.Add(new UsageEvent
        {
            OrganizationId = org,
            SubscriptionId = s!.Id,
            FeatureKey = feature,
            OperationId = operation,
            Quantity = quantity,
            PeriodStartsAt = access.PeriodStartsAt!.Value,
            PeriodEndsAt = access.PeriodEndsAt!.Value,
            CreatedAt = now
        });
        await db.SaveChangesAsync(ct);
        if (tx != null)
            await tx.CommitAsync(ct);
        return null;
    }
}
