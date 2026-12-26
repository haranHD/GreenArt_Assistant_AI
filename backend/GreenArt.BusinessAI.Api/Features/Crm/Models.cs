using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
namespace GreenArt.BusinessAI.Api.Features.Crm;

public sealed class Customer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId
    {
        get; set;
    }
    public DateTime CreatedAt
    {
        get; set;
    }
    public DateTime UpdatedAt
    {
        get; set;
    }
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
    public Guid CreatedByUserId
    {
        get; set;
    }
    [JsonIgnore]
    public Guid CreationOperationId
    {
        get; set;
    }
    [JsonIgnore] public string RequestHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    [JsonIgnore] public string NormalizedPhoneNumber { get; set; } = "";
    public string? AlternatePhoneNumber
    {
        get; set;
    }
    [JsonIgnore]
    public string? NormalizedAlternatePhoneNumber
    {
        get; set;
    }
    public string? Email
    {
        get; set;
    }
    public string? Address
    {
        get; set;
    }
    public string? PreferredLanguage
    {
        get; set;
    }
    public string? CustomerSource
    {
        get; set;
    }
    public string Status { get; set; } = "";
    public Guid? AssignedMemberId
    {
        get; set;
    }
    public DateTime? ArchivedAt
    {
        get; set;
    }
}
public sealed class CustomerRequirement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId
    {
        get; set;
    }
    public DateTime CreatedAt
    {
        get; set;
    }
    public DateTime UpdatedAt
    {
        get; set;
    }
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
    public Guid CustomerId
    {
        get; set;
    }
    public string PropertyType { get; set; } = "";
    public string TransactionType { get; set; } = "";
    public string PreferredLocation { get; set; } = "";
    [Precision(18, 2), JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? MinimumBudget
    {
        get; set;
    }
    [Precision(18, 2), JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? MaximumBudget
    {
        get; set;
    }
    [Precision(18, 4), JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? MinimumArea
    {
        get; set;
    }
    [Precision(18, 4), JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? MaximumArea
    {
        get; set;
    }
    public string? AreaUnit
    {
        get; set;
    }
    public string? Notes
    {
        get; set;
    }
    public DateTime? ArchivedAt
    {
        get; set;
    }
}
public sealed class CustomerFollowUp
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId
    {
        get; set;
    }
    public DateTime CreatedAt
    {
        get; set;
    }
    public DateTime UpdatedAt
    {
        get; set;
    }
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
    public Guid CustomerId
    {
        get; set;
    }
    public Guid CreatedByUserId
    {
        get; set;
    }
    public Guid AssignedMemberId
    {
        get; set;
    }
    public string FollowUpType { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Description
    {
        get; set;
    }
    public DateTime ScheduledAt
    {
        get; set;
    }
    public string Status { get; set; } = "";
    public DateTime? CompletedAt
    {
        get; set;
    }
}
public sealed class CustomerActivity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId
    {
        get; set;
    }
    public DateTime CreatedAt
    {
        get; set;
    }
    public Guid CustomerId
    {
        get; set;
    }
    public Guid CreatedByUserId
    {
        get; set;
    }
    public string ActivityType { get; set; } = "";
    public string Description { get; set; } = "";
}
