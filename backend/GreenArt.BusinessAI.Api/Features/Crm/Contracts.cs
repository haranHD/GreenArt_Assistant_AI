using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.ComponentModel.DataAnnotations;
namespace GreenArt.BusinessAI.Api.Features.Crm;

public record Contact(string FullName, string PhoneNumber, string? AlternatePhoneNumber, string? Email, string? Address, string? PreferredLanguage, string? CustomerSource, string Status, bool ConfirmDuplicate = false, Guid? Version = null);
public record Creation(Guid OperationId, Contact Customer, Guid? AssignedMemberId, RequirementInput[]? Requirements);
public record RequirementInput(string PropertyType, string TransactionType, string PreferredLocation, decimal? MinimumBudget, decimal? MaximumBudget, decimal? MinimumArea, decimal? MaximumArea, string? AreaUnit, string? Notes, Guid? Version = null);
public record FollowInput(Guid AssignedMemberId, string FollowUpType, string Title, string? Description, string ScheduledAt, Guid? Version = null);
public record Revision(Guid Version, bool Confirm = false, Guid? AssignedMemberId = null);
public record NoteInput(string Text);
public record DuplicateInput(string PhoneNumber, string? AlternatePhoneNumber, Guid? ExcludeId);
public class Filters
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search
    {
        get; set;
    }
    public string? Status
    {
        get; set;
    }
    public Guid? MemberId
    {
        get; set;
    }
    public string? PropertyType
    {
        get; set;
    }
    public string? TransactionType
    {
        get; set;
    }
    public string? Location
    {
        get; set;
    }
    public decimal? MinBudget
    {
        get; set;
    }
    public decimal? MaxBudget
    {
        get; set;
    }
    public bool Archived
    {
        get; set;
    }
    public string Sort { get; set; } = "updatedAt";
    public string Direction { get; set; } = "desc";
    public string View { get; set; } = "all";
}
public sealed partial class CrmService
{
    static string? Clean(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        Check(text.Length <= max && !text.Contains('\0'), "INVALID_TEXT");
        return text.Trim();
    }
    static string Required(string? text, int max = 200) => Clean(text, max) ?? throw new CrmError(400, "REQUIRED_FIELD");
    public static string Phone(string value)
    {
        var n = Regex.Replace(Required(value, 32), @"[\s().-]", "");
        if (n.StartsWith("00"))
            n = "+" + n[2..];
        if (Regex.IsMatch(n, @"^0?[1-9][0-9]{9}$"))
            n = "+91" + n[^10..];
        if (Regex.IsMatch(n, @"^91[1-9][0-9]{9}$"))
            n = "+" + n;
        Check(Regex.IsMatch(n, @"^\+[1-9][0-9]{7,14}$") && (!n.StartsWith("+91") || Regex.IsMatch(n, @"^\+91[1-9][0-9]{9}$")), "INVALID_PHONE");
        return n;
    }
    static void Range(decimal? min, decimal? max, int scale, string error)
    {
        foreach (var v in new[] { min, max })
        if (v.HasValue)
            Check(v >= 0 && v < (scale == 2 ? 10000000000000000m : 100000000000000m) && decimal.Round(v.Value, scale) == v, error);
        Check(!(min > max), error);
    }
    async Task<object> Page<T>(IQueryable<T> items, Filters q)
    {
        Check(q.Page is >= 1 and <= 1000000 && q.PageSize is >= 1 and <= 100);
        return new
        {
            total = await items.CountAsync(ct),
            items = await items.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToListAsync(ct)
        };
    }
}
