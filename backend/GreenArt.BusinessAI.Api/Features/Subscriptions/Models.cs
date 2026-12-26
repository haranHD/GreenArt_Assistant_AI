using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;


namespace GreenArt.BusinessAI.Api.Features.Subscriptions;

public enum Feature { AI_ASSISTANT, CRM, LEAD_MANAGEMENT, OCR, META_ADS, AUTOMATION, REPORTS }
public enum Period { SubscriptionTerm, CalendarMonth }
public enum State { NoSubscription, PendingActivation, Active, Expired, Suspended, Cancelled }

public sealed class Plan
{
    public Guid Id { get; init; } = Guid.NewGuid();
    [MaxLength(100)] public required string Code { get; init; }
    [MaxLength(80)] public required string PackageKey { get; init; }
    public required int Version { get; init; }
    [MaxLength(150)] public required string Name { get; init; }
    [MaxLength(1000)] public string? Description { get; init; }
    public required long PriceMinorUnits { get; init; }
    [MaxLength(3)] public required string Currency { get; init; }
    public int DurationMonths { get; init; } = 3;
    public required int MaxTeamMembers { get; init; }
    public bool IsActive { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<Benefit> Features { get; init; } = [];
}

public sealed class Benefit
{
    [JsonIgnore] public Guid Id { get; init; } = Guid.NewGuid();
    [JsonIgnore] public Guid SubscriptionPlanId { get; set; }
    public required Feature FeatureKey { get; init; }
    public required bool IsEnabled { get; init; }
    public long? UsageLimit { get; init; }
    public Period? UsagePeriod { get; init; }
}

public sealed class Subscription
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid OrganizationId { get; init; }
    public Guid SubscriptionPlanId { get; set; }
    public Plan Plan { get; set; } = null!;
    public State Status { get; set; } = State.PendingActivation;
    [MaxLength(32)] public required string GrantSource { get; init; }
    public DateTime? StartsAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public DateTime? SuspendedAt { get; set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class UsageEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid SubscriptionId { get; init; }
    public Guid OrganizationId { get; init; }
    public Feature FeatureKey { get; init; }
    public long Quantity { get; init; }
    public Guid OperationId { get; init; }
    public DateTime PeriodStartsAt { get; init; }
    public DateTime PeriodEndsAt { get; init; }
    public DateTime CreatedAt { get; init; }
}
