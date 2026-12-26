using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GreenArt.BusinessAI.Api.Features.Subscriptions;

public static class Lifecycle
{
    public static State Effective(this Subscription s, DateTime now) => s.Status switch
    {
        State.Active or State.Suspended when now >= s.ExpiresAt => State.Expired,
        State.Active or State.Suspended when now < s.StartsAt => State.PendingActivation,
        _ => s.Status
    };

    public static void Transition(Subscription s, string operation, DateTime now, DateTime? scheduled = null)
    {
        switch(operation, s.Effective(now))
        {
            case ("activate", State.PendingActivation) when s.Status == State.PendingActivation && s.Plan.IsActive && s.Plan.PublishedAt != null:
                var start = scheduled ?? now;
                if(start < now) throw new InvalidOperationException("Cannot backdate activation.");
                s.StartsAt = start;
                s.ExpiresAt = start.AddMonths(s.Plan.DurationMonths);
                s.ActivatedAt = now;
                s.Status = State.Active;
                break;
            case ("suspend", State.Active):
                s.SuspendedAt = now;
                s.Status = State.Suspended;
                break;
            case ("resume", State.Suspended):
                s.SuspendedAt = null;
                s.Status = State.Active;
                break;
            case ("cancel", State.Active or State.Suspended or State.PendingActivation):
                s.CancelledAt = now;
                s.Status = State.Cancelled;
                break;
            case ("expire", State.Active or State.Suspended) when now > s.StartsAt && s.GrantSource == "Development":
                s.ExpiresAt = now;
                s.Status = State.Expired;
                break;
            default: throw new InvalidOperationException("Invalid subscription transition.");
        }
        s.UpdatedAt = now;
    }

    public static Task<Organization> LockOrganization(this BusinessDbContext db, Guid id, CancellationToken ct) =>
        db.Organizations.FromSqlInterpolated($"SELECT * FROM \"Organizations\" WHERE \"Id\" = {id} FOR UPDATE").SingleAsync(ct);
}
