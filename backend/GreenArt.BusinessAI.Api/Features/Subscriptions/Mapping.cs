using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GreenArt.BusinessAI.Api.Features.Subscriptions;

public static class Mapping
{
    public static void MapSubscriptions(this ModelBuilder model)
    {
        model.HasPostgresExtension("btree_gist");
        var p = model.Entity<Plan>();
        p.HasIndex(x=>x.Code).IsUnique();
        p.HasIndex(x=>new {x.PackageKey,x.Version}).IsUnique();
        p.ToTable(t=>t.HasCheckConstraint("CK_PlanTerms", """
            "PriceMinorUnits" >= 0 AND "PriceMinorUnits" <= 9007199254740991 AND "Version" > 0
            AND "DurationMonths" = 3 AND "MaxTeamMembers" >= 1 AND "Currency" ~ '^[A-Z]{3}$'
            AND length(trim("Name")) > 0 AND length(trim("Code")) > 0 AND length(trim("PackageKey")) > 0
            AND (NOT "IsActive" OR "PublishedAt" IS NOT NULL)
            """));
        var b = model.Entity<Benefit>();
        b.HasIndex(x=>new {x.SubscriptionPlanId,x.FeatureKey}).IsUnique();
        b.Property(x=>x.FeatureKey).HasConversion<string>().HasMaxLength(80);
        b.Property(x=>x.UsagePeriod).HasConversion<string>().HasMaxLength(32);
        p.HasMany(x=>x.Features).WithOne().HasForeignKey(x=>x.SubscriptionPlanId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t=>t.HasCheckConstraint("CK_Allowance", """
            ("UsageLimit" IS NULL AND "UsagePeriod" IS NULL) OR
            ("UsageLimit" IS NOT NULL AND "UsageLimit" BETWEEN 0 AND 9007199254740991
             AND "UsagePeriod" IS NOT NULL AND "UsagePeriod" IN ('CalendarMonth','SubscriptionTerm'))
            """));
        var s = model.Entity<Subscription>();
        s.HasAlternateKey(x=>new {x.OrganizationId,x.Id});
        s.Property(x=>x.Status).HasConversion<string>().HasMaxLength(32);
        s.HasOne(x=>x.Plan).WithMany().HasForeignKey(x=>x.SubscriptionPlanId).OnDelete(DeleteBehavior.Restrict);
        s.HasOne<Organization>().WithMany().HasForeignKey(x=>x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        s.ToTable(t=>t.HasCheckConstraint("CK_SubscriptionWindow", """
            "Status" IN ('PendingActivation','Active','Expired','Suspended','Cancelled')
            AND (("Status" IN ('PendingActivation','Cancelled') AND "StartsAt" IS NULL AND "ExpiresAt" IS NULL)
              OR ("StartsAt" IS NOT NULL AND "ExpiresAt" IS NOT NULL AND "ExpiresAt" > "StartsAt" AND "ActivatedAt" IS NOT NULL))
            """));
        var e = model.Entity<UsageEvent>();
        e.Property(x=>x.FeatureKey).HasConversion<string>().HasMaxLength(80);
        e.HasIndex(x=>new {x.OrganizationId,x.OperationId}).IsUnique();
        e.HasIndex(x=>new {x.OrganizationId,x.SubscriptionId,x.FeatureKey,x.PeriodStartsAt});
        e.HasOne<Subscription>().WithMany().HasForeignKey(x=>new {x.OrganizationId,x.SubscriptionId})
            .HasPrincipalKey(x=>new {x.OrganizationId,x.Id}).OnDelete(DeleteBehavior.Restrict);
        e.ToTable(t=>t.HasCheckConstraint("CK_Usage", """
            "Quantity" > 0 AND "PeriodStartsAt" <= "CreatedAt" AND "CreatedAt" < "PeriodEndsAt"
            """));
    }
}
