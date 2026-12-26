using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
using GreenArt.BusinessAI.Api.Features.Authorization;
using GreenArt.BusinessAI.Api.Features.Subscriptions;
namespace GreenArt.BusinessAI.Api.Features.Crm;

public sealed class CrmError(int status, string code) : Exception(code)
{
    public int Status => status;
}
public sealed partial class CrmService(BusinessDbContext db, OrganizationContext scope, Entitlements access, TimeProvider clock)
{
    Guid Org => scope.Membership.OrganizationId;
    Guid Actor => scope.User.Id;
    OrganizationMember member = null!;
    bool Sales => member.Role == Role.SalesRepresentative;
    bool Owner => member.Role == Role.Owner;
    DateTime Now => clock.GetUtcNow().UtcDateTime;
    CancellationToken ct;
    IQueryable<Customer> Visible => db.Customers.Where(c => c.OrganizationId == Org && (!Sales || c.AssignedMemberId == member.Id));
    static void Check(bool ok, string code = "INVALID_REQUEST", int status = 400)
    {
        if (!ok)
            throw new CrmError(status, code);
    }
    internal async Task<object> Run(bool write, Func<Task<object>> action, CancellationToken cancel)
    {
        ct = cancel;
        await using var tx = write ? await db.Database.BeginTransactionAsync(ct) : null;
        if (write)
            await db.LockOrganization(Org, ct);
        member = await scope.Accessible.SingleOrDefaultAsync(x => x.OrganizationId == Org, ct) ?? throw new CrmError(403, "ORGANIZATION_ACCESS_DENIED");
        var denial = await access.CrmDenial(member, write, ct);
        if (denial != null)
            throw new CrmError(403, denial);
        var result = await action();
        if (tx != null)
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        return result;
    }
    async Task<Customer> Find(Guid id, bool archived = false)
    {
        var c = await Visible.SingleOrDefaultAsync(x => x.Id == id && (x.ArchivedAt == null || (archived && Owner)), ct);
        return c ?? throw new CrmError(404, "CUSTOMER_NOT_FOUND");
    }
    async Task Assignable(Guid? id)
    {
        if (id != null)
            Check(await scope.Team.AnyAsync(x => x.Id == id && x.IsActive && x.User.IsActive, ct), "INVALID_MEMBER_ASSIGNMENT");
    }
    void Log(Guid id, string kind, string message)
    {
        db.CustomerActivities.Add(new()
        {
            OrganizationId = Org,
            CustomerId = id,
            CreatedAt = Now,
            CreatedByUserId = Actor,
            ActivityType = kind,
            Description = message
        });
    }
    static void Match(Guid current, Guid? expected) => Check(current == expected, "CONCURRENCY_CONFLICT", 409);
}
