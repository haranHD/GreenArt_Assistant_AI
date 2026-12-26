using GreenArt.BusinessAI.Api.Features.Subscriptions;
using System.ComponentModel.DataAnnotations;
using GreenArt.BusinessAI.Api.Data;
using GreenArt.BusinessAI.Api.Features.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GreenArt.BusinessAI.Api.Features.Organizations;

public record WorkspaceInput([Required, MaxLength(150)] string Name, [Required] BusinessType? BusinessType);
public record NewMember(Guid UserId, Role? Role);
public record ChangeMember(Role? Role, bool? IsActive);
public record Workspace(Guid Id, string Name, BusinessType BusinessType, Role Role);

[ApiController]
[Route("api/v1/business")]
public class OrganizationsController(BusinessDbContext db, OrganizationContext scope, Entitlements entitlements) : ControllerBase
{
    private Task<List<Workspace>> List(CancellationToken ct) => scope.Accessible.OrderBy(m => m.Organization.Name)
        .Select(m => new Workspace(m.OrganizationId, m.Organization.Name, m.Organization.BusinessType, m.Role)).ToListAsync(ct);

    [Authorize(Policies.User), HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) => Ok(new
    {
        user = new { scope.User.Id, name = scope.User.DisplayName, scope.User.Email },
        memberships = await List(ct)
    });

    [Authorize(Policies.User), HttpGet("organizations")]
    public Task<List<Workspace>> Organizations(CancellationToken ct) => List(ct);

    [Authorize(Policies.User), HttpPost("organizations")]
    public async Task<IActionResult> Create(WorkspaceInput input, CancellationToken ct)
    {
        var org = new Organization { Name = input.Name.Trim(), BusinessType = input.BusinessType!.Value };
        db.OrganizationMembers.Add(new OrganizationMember { Organization = org, UserId = scope.User.Id, Role = Role.Owner });
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Details), new { organizationId = org.Id },
            new Workspace(org.Id, org.Name, org.BusinessType, Role.Owner));
    }

    private const string Org = "organizations/{organizationId:guid}";
    private const string Team = Org + "/members";

    [Authorize(Policies.Member), HttpGet(Org)]
    public Workspace Details(Guid organizationId)
    {
        var org = scope.Membership.Organization;
        return new(org.Id, org.Name, org.BusinessType, scope.Membership.Role);
    }

    [Authorize(Policies.Team), HttpGet(Team)]
    public async Task<IActionResult> Members(Guid organizationId, CancellationToken ct) =>
        Ok(await scope.Team.OrderBy(m => m.User.DisplayName).Select(m => new
        {
            m.Id,
            m.UserId,
            name = m.User.DisplayName,
            m.Role,
            m.IsActive,
            userActive = m.User.IsActive
        }).ToListAsync(ct));

    // Serialize writes per organization, then recheck authority after waiting for the lock.
    private async Task<IActionResult> Write(Guid id, Func<Organization, Task<IActionResult>> change, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var org = await db.LockOrganization(id, ct);
        if (!org.IsActive || !await scope.Accessible.AnyAsync(m => m.OrganizationId == id && m.Role == Role.Owner, ct))
            return Forbid();
        var result = await change(org);
        if (result is not NoContentResult) return result;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return result;
    }

    [Authorize(Policies.Owner), HttpPatch(Org)]
    public Task<IActionResult> Edit(Guid organizationId, WorkspaceInput input, CancellationToken ct) =>
        Write(organizationId, org =>
        {
            org.Name = input.Name.Trim();
            org.BusinessType = input.BusinessType!.Value;
            return Task.FromResult<IActionResult>(NoContent());
        }, ct);

    private ObjectResult SeatProblem(string code)
    {
        var result = Problem(statusCode: code is "SEAT_LIMIT_REACHED" or "ORGANIZATION_OVER_LIMIT" ? 409 : 403,
            title: "An available subscription seat is required.");
        ((ProblemDetails)result.Value!).Extensions["code"] = code;
        return result;
    }

    [Authorize(Policies.Owner), HttpPost(Team)]
    public Task<IActionResult> Add(Guid organizationId, NewMember input, CancellationToken ct) =>
        Write(organizationId, async org =>
        {
            if (input.Role is null || !await db.BusinessUsers.AnyAsync(u => u.Id == input.UserId && u.IsActive, ct))
                return Problem(statusCode: 400, title: "An active business user and role are required.");
            if (await scope.Team.AnyAsync(m => m.UserId == input.UserId, ct))
                return Problem(statusCode: 409, title: "Membership already exists.");
            if (await entitlements.SeatDenial(organizationId, ct) is { } code) return SeatProblem(code);
            db.OrganizationMembers.Add(new OrganizationMember { OrganizationId = org.Id, UserId = input.UserId, Role = input.Role.Value });
            return NoContent();
        }, ct);

    [Authorize(Policies.Owner), HttpDelete(Team + "/{memberId:guid}")]
    public Task<IActionResult> Remove(Guid organizationId, Guid memberId, CancellationToken ct) =>
        Change(organizationId, memberId, new(null, false), ct);

    [Authorize(Policies.Owner), HttpPatch(Team + "/{memberId:guid}")]
    public Task<IActionResult> Change(Guid organizationId, Guid memberId, ChangeMember input, CancellationToken ct) =>
        Write(organizationId, async _ =>
        {
            var member = await scope.Team.SingleOrDefaultAsync(m => m.Id == memberId, ct);
            if (member is null) return NotFound();
            if (input.Role is null && input.IsActive is null) return BadRequest();
            if (input.IsActive == true && !await db.BusinessUsers.AnyAsync(u => u.Id == member.UserId && u.IsActive, ct))
                return Problem(statusCode: 409, title: "The user is inactive.");
            if (!member.IsActive && input.IsActive == true && await entitlements.SeatDenial(organizationId, ct) is { } code) return SeatProblem(code);
            if (member.Role == Role.Owner && member.IsActive &&
                (input.IsActive == false || input.Role is not null and not Role.Owner) &&
                !await scope.Team.AnyAsync(m => m.Id != memberId && m.Role == Role.Owner && m.IsActive && m.User.IsActive, ct))
                return Problem(statusCode: 409, title: "At least one active owner is required.");
            member.IsActive = input.IsActive ?? member.IsActive;
            member.Role = input.Role ?? member.Role;
            return NoContent();
        }, ct);
}
