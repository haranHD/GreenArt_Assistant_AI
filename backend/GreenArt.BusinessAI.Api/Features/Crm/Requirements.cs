using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
namespace GreenArt.BusinessAI.Api.Features.Crm;

public sealed partial class CrmService
{
    IQueryable<CustomerRequirement> RequirementsFor(Guid id) => db.CustomerRequirements.Where(x => x.OrganizationId == Org && x.CustomerId == id && x.ArchivedAt == null);
    internal async Task<object> Requirements(Guid id, Filters q)
    {
        await Find(id, true);
        return await Page(RequirementsFor(id).OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id), q);
    }
    void SetRequirement(CustomerRequirement r, RequirementInput d)
    {
        Check(CrmMapping.PropertyType.Contains(d.PropertyType) && CrmMapping.TransactionType.Contains(d.TransactionType));
        Range(d.MinimumBudget, d.MaximumBudget, 2, "INVALID_BUDGET_RANGE");
        Range(d.MinimumArea, d.MaximumArea, 4, "INVALID_AREA_RANGE");
        Check(d.AreaUnit == null ? d.MinimumArea == null && d.MaximumArea == null : CrmMapping.AreaUnit.Contains(d.AreaUnit), "INVALID_AREA_UNIT");
        r.PropertyType = d.PropertyType;
        r.TransactionType = d.TransactionType;
        r.PreferredLocation = Required(d.PreferredLocation, 250);
        r.MinimumBudget = d.MinimumBudget;
        r.MaximumBudget = d.MaximumBudget;
        r.MinimumArea = d.MinimumArea;
        r.MaximumArea = d.MaximumArea;
        r.AreaUnit = d.AreaUnit;
        r.Notes = Clean(d.Notes, 2000);
        r.UpdatedAt = Now;
        r.Version = Guid.NewGuid();
    }
    CustomerRequirement AddRequirement(Guid id, RequirementInput d)
    {
        var r = new CustomerRequirement { OrganizationId = Org, CustomerId = id, CreatedAt = Now };
        SetRequirement(r, d);
        db.CustomerRequirements.Add(r);
        Log(id, "RequirementAdded", "Property requirement added");
        return r;
    }
    internal async Task<object> Requirement(Guid id, RequirementInput? d, Guid? key = null, Guid? version = null)
    {
        await Find(id);
        if (key == null)
            return AddRequirement(id, d!);
        var r = await RequirementsFor(id).SingleOrDefaultAsync(x => x.Id == key, ct) ?? throw new CrmError(404, "REQUIREMENT_NOT_FOUND");
        Match(r.Version, d?.Version ?? version);
        if (d == null)
        {
            r.ArchivedAt = r.UpdatedAt = Now;
            r.Version = Guid.NewGuid();
            Log(id, "RequirementArchived", "Requirement removed");
        }
        else
        {
            SetRequirement(r, d);
            Log(id, "RequirementUpdated", "Requirement updated");
        }
        return r;
    }
    internal async Task<object> Activities(Guid id, Filters q)
    {
        await Find(id, true);
        return await Page(from a in db.CustomerActivities
                          join u in db.BusinessUsers on a.CreatedByUserId equals u.Id
                          where a.OrganizationId == Org && a.CustomerId == id
                          orderby a.CreatedAt descending, a.Id
                          select new
                          {
                              a.Id,
                              a.Description,
                              a.ActivityType,
                              a.CreatedAt,
                              a.CreatedByUserId,
                              u.DisplayName
                          }, q);
    }
    internal async Task<object> Note(Guid id, NoteInput d)
    {
        await Find(id);
        Log(id, "Note", Required(d.Text, 3000));
        return new
        {
            saved = true
        };
    }
}
