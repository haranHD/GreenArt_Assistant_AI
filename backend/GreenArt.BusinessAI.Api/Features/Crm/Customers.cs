using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text.Json;
using GreenArt.BusinessAI.Api.Features.Subscriptions;
namespace GreenArt.BusinessAI.Api.Features.Crm;

public sealed partial class CrmService
{
    internal async Task<object> Customers(Filters q)
    {
        Check(!q.Archived || Owner, "INSUFFICIENT_ROLE", 403);
        Check(!Sales || q.MemberId == null || q.MemberId == member.Id, "INSUFFICIENT_ROLE", 403);
        var rows = Visible.Where(x => (x.ArchivedAt != null) == q.Archived);
        if (q.MemberId != null)
            rows = rows.Where(x => x.AssignedMemberId == q.MemberId);
        if (q.Status != null)
        {
            Check(CrmMapping.Status.Contains(q.Status));
            rows = rows.Where(x => x.Status == q.Status);
        }
        if (Clean(q.Search, 200)?.ToLowerInvariant() is string term)
        {
            var digits = new string(term.Where(char.IsAsciiDigit).ToArray());
            rows = rows.Where(x => x.FullName.ToLower().Contains(term) || (x.Email != null && x.Email.ToLower().Contains(term)) ||
            (digits != "" && (x.NormalizedPhoneNumber.Contains(digits) || (x.NormalizedAlternatePhoneNumber != null && x.NormalizedAlternatePhoneNumber.Contains(digits)))));
        }
        var loc = Clean(q.Location, 250)?.ToLowerInvariant();
        if (q.PropertyType != null || q.TransactionType != null || loc != null || q.MinBudget != null || q.MaxBudget != null)
        {
            Range(q.MinBudget, q.MaxBudget, 2, "INVALID_BUDGET_RANGE");
            Check((q.PropertyType == null || CrmMapping.PropertyType.Contains(q.PropertyType)) && (q.TransactionType == null || CrmMapping.TransactionType.Contains(q.TransactionType)));
            rows = rows.Where(x => db.CustomerRequirements.Any(r => r.OrganizationId == Org && r.CustomerId == x.Id && r.ArchivedAt == null &&
            (q.PropertyType == null || q.PropertyType == r.PropertyType) && (q.TransactionType == null || q.TransactionType == r.TransactionType) &&
            (loc == null || r.PreferredLocation.ToLower().Contains(loc)) && (q.MinBudget == null || r.MaximumBudget >= q.MinBudget) && (q.MaxBudget == null || r.MinimumBudget <= q.MaxBudget || (r.MinimumBudget == null && r.MaximumBudget <= q.MaxBudget))));
        }
        Check(q.Direction is "asc" or "desc");
        var asc = q.Direction == "asc";
        var sorted = q.Sort switch
        {
            "fullName" => asc ? rows.OrderBy(x => x.FullName) : rows.OrderByDescending(x => x.FullName),
            "createdAt" => asc ? rows.OrderBy(x => x.CreatedAt) : rows.OrderByDescending(x => x.CreatedAt),
            "updatedAt" => asc ? rows.OrderBy(x => x.UpdatedAt) : rows.OrderByDescending(x => x.UpdatedAt),
            _ => throw new CrmError(400, "INVALID_SORT")
        };
        return await Page(sorted.ThenBy(x => x.Id), q);
    }
    internal async Task<object> Detail(Guid id) => await Find(id, true);
    async Task<bool> Duplicate(DuplicateInput d)
    {
        var p = Phone(d.PhoneNumber);
        var a = Clean(d.AlternatePhoneNumber, 32) is string alt ? Phone(alt) : p;
        return await Visible.AnyAsync(x => x.Id != d.ExcludeId && x.ArchivedAt == null && (x.NormalizedPhoneNumber == p || x.NormalizedPhoneNumber == a || x.NormalizedAlternatePhoneNumber == p || x.NormalizedAlternatePhoneNumber == a), ct);
    }
    internal async Task<object> Duplicates(DuplicateInput d) => new { duplicate = await Duplicate(d) };
    async Task Apply(Customer c, Contact d)
    {
        Check(CrmMapping.Status.Contains(d.Status), "INVALID_CUSTOMER_STATUS");
        c.FullName = Required(d.FullName);
        c.Email = Clean(d.Email, 254);
        Check(c.Email == null || new EmailAddressAttribute().IsValid(c.Email), "INVALID_EMAIL");
        c.Address = Clean(d.Address, 1500);
        c.PreferredLanguage = Clean(d.PreferredLanguage, 50);
        c.CustomerSource = Clean(d.CustomerSource, 100);
        var p = Phone(d.PhoneNumber);
        var a = Clean(d.AlternatePhoneNumber, 32) is string n ? Phone(n) : null;
        if (!d.ConfirmDuplicate && (p != c.NormalizedPhoneNumber || a != c.NormalizedAlternatePhoneNumber))
            Check(!await Duplicate(new(p, a, c.Id)), "DUPLICATE_CUSTOMER_WARNING", 409);
        c.PhoneNumber = d.PhoneNumber.Trim();
        c.NormalizedPhoneNumber = p;
        c.AlternatePhoneNumber = Clean(d.AlternatePhoneNumber, 32);
        c.NormalizedAlternatePhoneNumber = a;
        if (c.Status != "" && c.Status != d.Status)
        {
            Check(!Sales || !c.Status.StartsWith("Closed"), "INSUFFICIENT_ROLE", 403);
            Log(c.Id, "StatusChanged", c.Status + " → " + d.Status);
        }
        c.Status = d.Status;
        c.UpdatedAt = Now;
        c.Version = Guid.NewGuid();
    }
    internal async Task<object> Create(Creation d)
    {
        Check(d.OperationId != Guid.Empty && d.Requirements is not { Length: > 30 });
        var hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(d)));
        var prior = await db.Customers.SingleOrDefaultAsync(x => x.OrganizationId == Org && x.CreationOperationId == d.OperationId, ct);
        if (prior != null)
        {
            Check(prior.CreatedByUserId == Actor && prior.RequestHash == hash, "OPERATION_CONFLICT", 409);
            return await Find(prior.Id);
        }
        Check(!Sales || d.AssignedMemberId == null || d.AssignedMemberId == member.Id, "INSUFFICIENT_ROLE", 403);
        await Assignable(d.AssignedMemberId);
        var c = new Customer { OrganizationId = Org, CreatedByUserId = Actor, CreatedAt = Now, AssignedMemberId = Sales ? member.Id : d.AssignedMemberId, CreationOperationId = d.OperationId, RequestHash = hash };
        await Apply(c, d.Customer);
        db.Customers.Add(c);
        Log(c.Id, "Created", "Customer created");
        foreach (var r in d.Requirements ?? [])
        {
            Check(r != null);
            AddRequirement(c.Id, r!);
        }
        Check(!await db.FeatureUsageEvents.AnyAsync(x => x.OrganizationId == Org && x.OperationId == d.OperationId, ct), "OPERATION_CONFLICT", 409);
        var denial = await access.Consume(scope, Feature.CRM, 1, d.OperationId, ct);
        if (denial != null)
            throw new CrmError(403, denial);
        return c;
    }
    internal async Task<object> Update(Guid id, Contact d)
    {
        var c = await Find(id);
        Match(c.Version, d.Version);
        await Apply(c, d);
        Log(id, "Updated", "Customer details updated");
        return c;
    }
    internal async Task<object> Change(Guid id, Revision d, string command)
    {
        var assign = command == "assign";
        Check(Owner || (assign && !Sales), "INSUFFICIENT_ROLE", 403);
        var c = await Find(id, command == "restore");
        Match(c.Version, d.Version);
        var pending = await db.CustomerFollowUps.Where(x => x.OrganizationId == Org && x.CustomerId == id && x.Status == "Pending").ToListAsync(ct);
        if (command == "restore")
        {
            Check(c.ArchivedAt != null);
            c.ArchivedAt = null;
            Log(id, "Restored", "Customer restored");
        }
        else
        {
            Check(pending.Count == 0 || d.Confirm, "CONFIRM_PENDING_FOLLOW_UPS", 409);
            if (assign)
            {
                Check(pending.Count == 0 || d.AssignedMemberId != null, "PENDING_REQUIRES_ASSIGNEE");
                await Assignable(d.AssignedMemberId);
                c.AssignedMemberId = d.AssignedMemberId;
                Log(id, "Assigned", d.AssignedMemberId is Guid mid ? "Assigned to " + await scope.Team.Where(m => m.Id == mid).Select(m => m.User.DisplayName).SingleAsync(ct) : "Assignment cleared");
            }
            else
            {
                c.ArchivedAt = Now;
                Log(id, "Archived", "Customer archived");
            }
            foreach (var f in pending)
            {
                if (assign)
                    f.AssignedMemberId = d.AssignedMemberId!.Value;
                else
                    f.Status = "Cancelled";
                f.Version = Guid.NewGuid();
                f.UpdatedAt = Now;
                Log(id, "FollowUpChanged", assign ? "Pending follow-up transferred" : "Pending follow-up cancelled");
            }
        }
        c.Version = Guid.NewGuid();
        c.UpdatedAt = Now;
        return c;
    }
}
