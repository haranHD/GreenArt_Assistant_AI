using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
namespace GreenArt.BusinessAI.Api.Features.Crm;

public static class CrmMapping
{
    public static readonly string[] Status = "New Contacted Interested SiteVisitScheduled Negotiation ClosedWon ClosedLost Inactive".Split(' ');
    public static readonly string[] PropertyType = "ResidentialLand AgriculturalLand CommercialLand IndividualHouse Apartment CommercialBuilding Other".Split(' ');
    public static readonly string[] TransactionType = "Buy Sell Rent Lease".Split(' ');
    public static readonly string[] AreaUnit = "SquareFeet Cent Acre SquareMeter".Split(' ');
    public static readonly string[] FollowUpType = "PhoneCall Meeting SiteVisit WhatsApp Email Other".Split(' ');
    public static void MapCrm(this ModelBuilder m)
    {
        var c = m.Entity<Customer>();
        c.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        c.HasOne<BusinessUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        c.HasOne<OrganizationMember>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.AssignedMemberId }).HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        c.ToTable(t => t.HasCheckConstraint("CK_Status", """ "Status" IN ('New','Contacted','Interested','SiteVisitScheduled','Negotiation','ClosedWon','ClosedLost','Inactive') """));
        var r = m.Entity<CustomerRequirement>();
        r.HasOne<Customer>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.CustomerId }).HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);


        r.ToTable(t => t.HasCheckConstraint("CK_PropertyType", """ "PropertyType" IN ('ResidentialLand','AgriculturalLand','CommercialLand','IndividualHouse','Apartment','CommercialBuilding','Other') """));
        r.ToTable(t => t.HasCheckConstraint("CK_TransactionType", """ "TransactionType" IN ('Buy','Sell','Rent','Lease') """));
        r.ToTable(t => t.HasCheckConstraint("CK_AreaUnit", """ "AreaUnit" IN ('SquareFeet','Cent','Acre','SquareMeter') """));
        var f = m.Entity<CustomerFollowUp>();
        f.HasOne<Customer>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.CustomerId }).HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        f.HasOne<BusinessUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        f.HasOne<OrganizationMember>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.AssignedMemberId }).HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        f.ToTable(t => t.HasCheckConstraint("CK_FollowUpType", """ "FollowUpType" IN ('PhoneCall','Meeting','SiteVisit','WhatsApp','Email','Other') """));
        var a = m.Entity<CustomerActivity>();
        a.HasOne<Customer>().WithMany().HasForeignKey(x => new { x.OrganizationId, x.CustomerId }).HasPrincipalKey(x => new { x.OrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        a.HasOne<BusinessUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);


        c.HasIndex(x => new { x.OrganizationId, x.CreationOperationId }).IsUnique();
        c.HasIndex(x => new { x.OrganizationId, x.Status });
        c.HasIndex(x => new { x.OrganizationId, x.AssignedMemberId });
        c.HasIndex(x => new { x.OrganizationId, x.CreatedAt });
        c.HasIndex(x => new { x.OrganizationId, x.ArchivedAt });
        c.HasIndex(x => new { x.OrganizationId, x.NormalizedPhoneNumber });
        c.HasIndex(x => new { x.OrganizationId, x.NormalizedAlternatePhoneNumber });
        c.ToTable(t => t.HasCheckConstraint("CK_Contact", """ length(trim("FullName")) BETWEEN 1 AND 200 AND "NormalizedPhoneNumber" ~ '^[+][1-9][0-9]{7,14}$' """));
        r.HasIndex(x => new { x.OrganizationId, x.PropertyType, x.MaximumBudget });
        r.ToTable(t => t.HasCheckConstraint("CK_Ranges", """
("MinimumBudget" >= 0 AND "MaximumBudget" >= 0 AND "MinimumBudget" <= "MaximumBudget")
AND ("MinimumArea" >= 0 AND "MaximumArea" >= 0 AND "MinimumArea" <= "MaximumArea")
AND ("AreaUnit" IS NOT NULL OR ("MinimumArea" IS NULL AND "MaximumArea" IS NULL))
"""));
        f.HasIndex(x => new { x.OrganizationId, x.Status, x.ScheduledAt });
        f.HasIndex(x => new { x.OrganizationId, x.AssignedMemberId, x.Status, x.ScheduledAt });
        f.ToTable(t => t.HasCheckConstraint("CK_FollowStatus", """ "Status" IN ('Pending','Completed','Cancelled') AND ("Status"='Completed')=("CompletedAt" IS NOT NULL) """));
        a.HasIndex(x => new { x.OrganizationId, x.CustomerId, x.CreatedAt });
    }
}
