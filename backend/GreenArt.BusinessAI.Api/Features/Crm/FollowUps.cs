using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
namespace GreenArt.BusinessAI.Api.Features.Crm;

public sealed partial class CrmService
{
    static DateTime Today(DateTime now) => now.AddMinutes(330).Date.AddMinutes(-330);
    IQueryable<CustomerFollowUp> Tasks => db.CustomerFollowUps.Where(x => x.OrganizationId == Org && (!Sales || x.AssignedMemberId == member.Id));
    internal async Task<object> Dashboard()
    {
        var now = Now;
        var start = Today(now);
        var end = start.AddDays(1);
        var rows = Visible.Where(x => x.ArchivedAt == null);
        var pending = Tasks.Where(x => x.Status == "Pending" && rows.Any(c => c.Id == x.CustomerId));
        var team = await scope.Team.Where(m => !Sales || m.Id == member.Id).Select(m => new { m.Id, m.User.DisplayName, active = m.IsActive && m.User.IsActive, m.Role }).ToListAsync(ct);
        return new
        {
            team,
            memberId = member.Id,
            role = member.Role,
            serverTime = now,
            total = await rows.CountAsync(ct),
            active = await rows.CountAsync(x => x.Status != "ClosedWon" && x.Status != "ClosedLost" && x.Status != "Inactive", ct),
            newCustomers = await rows.CountAsync(x => x.Status == "New", ct),
            closed = await rows.CountAsync(x => x.Status == "ClosedWon", ct),
            today = await pending.CountAsync(x => x.ScheduledAt >= start && x.ScheduledAt < end, ct),
            overdue = await pending.CountAsync(x => x.ScheduledAt < now, ct)
        };
    }
    internal async Task<object> FollowUps(Filters q, Guid? id = null)
    {
        if (id != null)
            await Find(id.Value, true);
        var now = Now;
        var start = Today(now);
        var end = start.AddDays(1);
        var tasks = Tasks;
        if (q.MemberId != null)
            tasks = tasks.Where(x => x.AssignedMemberId == q.MemberId);
        if (q.Status != null)
        {
            Check(CrmMapping.FollowUpType.Contains(q.Status));
            tasks = tasks.Where(x => x.FollowUpType == q.Status);
        }
        tasks = q.View switch
        {
            "all" => tasks,
            "today" => tasks.Where(x => x.Status == "Pending" && x.ScheduledAt >= start && x.ScheduledAt < end),
            "upcoming" => tasks.Where(x => x.Status == "Pending" && x.ScheduledAt >= now),
            "overdue" => tasks.Where(x => x.Status == "Pending" && x.ScheduledAt < now),
            "completed" => tasks.Where(x => x.Status == "Completed"),
            _ => throw new CrmError(400, "INVALID_VIEW")
        };
        var term = Clean(q.Search, 200)?.ToLowerInvariant();
        return await Page(from f in tasks
                          join c in Visible on f.CustomerId equals c.Id
                          where (id == null ? c.ArchivedAt == null : c.Id == id) && (term == null || f.Title.ToLower().Contains(term) || c.FullName.ToLower().Contains(term))
                          orderby f.ScheduledAt, f.Id
                          select new
                          {
                              f.Id,
                              f.CustomerId,
                              c.FullName,
                              f.FollowUpType,
                              f.AssignedMemberId,
                              f.Title,
                              f.Description,
                              f.ScheduledAt,
                              f.CompletedAt,
                              f.Status,
                              f.Version,
                              overdue = f.Status == "Pending" && f.ScheduledAt < now
                          }, q);
    }
    internal async Task<object> Follow(Guid id, FollowInput? d, Guid? key = null, Revision? rev = null, string? status = null)
    {
        var c = await Find(id);
        var f = key == null ? new CustomerFollowUp { CustomerId = id, OrganizationId = Org, CreatedByUserId = Actor, CreatedAt = Now, Status = "Pending" } :
        await Tasks.SingleOrDefaultAsync(x => x.Id == key && x.CustomerId == id, ct) ?? throw new CrmError(404, "FOLLOW_UP_NOT_FOUND");
        if (key != null)
        {
            Match(f.Version, d?.Version ?? rev?.Version);
            Check(f.Status == "Pending", "FOLLOW_UP_CLOSED", 409);
        }
        if (d != null)
        {
            var valid = DateTimeOffset.TryParse(d.ScheduledAt, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var date);
            Check(valid && System.Text.RegularExpressions.Regex.IsMatch(d.ScheduledAt, @"T.*(Z|[+-][0-9]{2}:[0-9]{2})$") && date.UtcDateTime > Now, "INVALID_SCHEDULE");
            Check(CrmMapping.FollowUpType.Contains(d.FollowUpType));
            Check(!Sales || d.AssignedMemberId == member.Id, "INSUFFICIENT_ROLE", 403);
            await Assignable(d.AssignedMemberId);
            Check(d.AssignedMemberId == c.AssignedMemberId || await scope.Team.AnyAsync(m => m.Id == d.AssignedMemberId && m.Role != Role.SalesRepresentative, ct), "INVALID_MEMBER_ASSIGNMENT");
            f.AssignedMemberId = d.AssignedMemberId;
            f.Title = Required(d.Title);
            f.Description = Clean(d.Description, 2000);
            f.FollowUpType = d.FollowUpType;
            f.ScheduledAt = date.UtcDateTime;
            if (key == null)
                db.CustomerFollowUps.Add(f);
            Log(id, "FollowUp", key == null ? "Follow-up scheduled" : "Follow-up rescheduled");
        }
        else
        {
            f.Status = status!;
            if (status == "Completed")
                f.CompletedAt = Now;
            Log(id, "FollowUp", "Follow-up " + status);
        }
        f.UpdatedAt = Now;
        f.Version = Guid.NewGuid();
        return f;
    }
}
