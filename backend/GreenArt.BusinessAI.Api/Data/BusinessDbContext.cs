using GreenArt.BusinessAI.Api.Features.Crm;
using GreenArt.BusinessAI.Api.Features.Subscriptions;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace GreenArt.BusinessAI.Api.Data;

public enum BusinessType
{
    IndividualAgent, RealEstateAgency, BuilderDeveloper, Other
}
public enum Role
{
    Owner, Manager, SalesRepresentative
}

public abstract class Record
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class BusinessUser : Record
{
    [MaxLength(100)]
    public required string ExternalIdentityProvider
    {
        get; set;
    }
    [MaxLength(255)]
    public required string ExternalUserId
    {
        get; set;
    }
    [MaxLength(150)]
    public required string DisplayName
    {
        get; set;
    }
    [MaxLength(254)]
    public string? Email
    {
        get; set;
    }
}

public sealed class Organization : Record
{
    [MaxLength(150)]
    public required string Name
    {
        get; set;
    }
    public required BusinessType BusinessType
    {
        get; set;
    }
}

public sealed class OrganizationMember : Record
{
    public Guid OrganizationId
    {
        get; set;
    }
    public Organization Organization { get; set; } = null!;
    public Guid UserId
    {
        get; set;
    }
    public BusinessUser User { get; set; } = null!;
    public required Role Role
    {
        get; set;
    }
}

public sealed class BusinessDbContext(DbContextOptions<BusinessDbContext> options) : DbContext(options)
{
    public DbSet<BusinessUser> BusinessUsers => Set<BusinessUser>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();

    public DbSet<Plan> SubscriptionPlans => Set<Plan>();
    public DbSet<Benefit> PlanEntitlements => Set<Benefit>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<UsageEvent> FeatureUsageEvents => Set<UsageEvent>();

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerRequirement> CustomerRequirements => Set<CustomerRequirement>();
    public DbSet<CustomerFollowUp> CustomerFollowUps => Set<CustomerFollowUp>();
    public DbSet<CustomerActivity> CustomerActivities => Set<CustomerActivity>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.MapSubscriptions();
        model.MapCrm();
        model.Entity<BusinessUser>().HasIndex(u => new { u.ExternalIdentityProvider, u.ExternalUserId }).IsUnique();
        var org = model.Entity<Organization>();
        org.Property(o => o.BusinessType).HasConversion<string>().HasMaxLength(32);
        org.ToTable(t => t.HasCheckConstraint("CK_BusinessType",
            "\"BusinessType\" IN ('IndividualAgent','RealEstateAgency','BuilderDeveloper','Other')"));
        var member = model.Entity<OrganizationMember>();
        member.Property(m => m.Role).HasConversion<string>().HasMaxLength(32);
        member.ToTable(t => t.HasCheckConstraint("CK_Role", "\"Role\" IN ('Owner','Manager','SalesRepresentative')"));
        member.HasIndex(m => new { m.OrganizationId, m.UserId }).IsUnique();
        member.HasOne(m => m.User).WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Restrict);
        member.HasOne(m => m.Organization).WithMany().HasForeignKey(m => m.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Record>().Where(e => e.State == EntityState.Modified))
            entry.Entity.UpdatedAt = DateTime.UtcNow;
        return base.SaveChangesAsync(cancellationToken);
    }
}
