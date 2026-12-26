using System.Security.Claims;
using GreenArt.BusinessAI.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GreenArt.BusinessAI.Api.Features.Authorization;

public static class Policies
{
    public const string User = "AuthenticatedBusinessUser", Member = "ActiveOrganizationMember",
        Owner = "OrganizationOwner", Team = "OrganizationManagerOrOwner";

    public static void Configure(AuthorizationOptions options)
    {
        foreach (var policy in new[] { User, Member, Owner, Team })
            options.AddPolicy(policy, p => p.RequireAuthenticatedUser().AddRequirements(new Access(policy)));
    }
}

public record Access(string Policy) : IAuthorizationRequirement;

public sealed class OrganizationContext(BusinessDbContext db)
{
    public BusinessUser User { get; internal set; } = null!;
    public OrganizationMember Membership { get; internal set; } = null!;
    public IQueryable<OrganizationMember> Accessible => db.OrganizationMembers.AsNoTracking()
        .Where(m => m.UserId == User.Id && m.IsActive && m.User.IsActive && m.Organization.IsActive);
    public IQueryable<OrganizationMember> Team => db.OrganizationMembers
        .Where(m => m.OrganizationId == Membership.OrganizationId);
}

public sealed class AccessHandler(BusinessDbContext db, OrganizationContext scope) : AuthorizationHandler<Access>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, Access requirement)
    {
        if (context.Resource is not HttpContext http || context.User.Identity?.IsAuthenticated != true) return;
        var ct = http.RequestAborted;
        var subject = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var provider = context.User.FindFirstValue("provider");
        var user = await db.BusinessUsers.AsNoTracking().SingleOrDefaultAsync(u =>
            u.ExternalIdentityProvider == provider && u.ExternalUserId == subject && u.IsActive, ct);
        if (user is null) return;
        scope.User = user;
        if (requirement.Policy != Policies.User)
        {
            if (!Guid.TryParse(http.Request.RouteValues["organizationId"]?.ToString(), out var id)) return;
            var member = await scope.Accessible.Include(m => m.Organization)
                .SingleOrDefaultAsync(m => m.OrganizationId == id, ct);
            if (member is null) return;
            scope.Membership = member;
            if (requirement.Policy == Policies.Owner && member.Role != Role.Owner ||
                requirement.Policy == Policies.Team && member.Role == Role.SalesRepresentative) return;

        }
        context.Succeed(requirement);
    }
}
