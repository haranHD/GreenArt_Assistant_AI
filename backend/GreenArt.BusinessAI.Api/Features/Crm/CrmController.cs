using GreenArt.BusinessAI.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GreenArt.BusinessAI.Api.Features.Authorization;
namespace GreenArt.BusinessAI.Api.Features.Crm;

[ApiController, Authorize(Policies.Member), Route("api/v1/business/organizations/{organizationId:guid}/crm")]
public class CrmController(CrmService service) : ControllerBase
{
    async Task<IActionResult> Execute(bool write, Func<Task<object>> action)
    {
        try
        {
            return Ok(await service.Run(write, action, HttpContext.RequestAborted));
        }
        catch (CrmError e) { return Failure(e.Status, e.Message); }
        catch (DbUpdateConcurrencyException) { return Failure(409, "CONCURRENCY_CONFLICT"); }
    }
    ObjectResult Failure(int status, string code)
    {
        var result = Problem(statusCode: status);
        ((ProblemDetails)result.Value!).Extensions["code"] = code;
        return result;
    }
    [HttpGet("dashboard")]
    public Task<IActionResult> Dashboard() => Execute(false, () => service.Dashboard());
    [HttpGet("customers")]
    public Task<IActionResult> Customers([FromQuery] Filters input) => Execute(false, () => service.Customers(input));
    [HttpPost("customers")]
    public Task<IActionResult> Create([FromBody] Creation input) => Execute(true, () => service.Create(input));
    [HttpPost("customers/check-duplicates")]
    public Task<IActionResult> CheckDuplicates([FromBody] DuplicateInput input) => Execute(false, () => service.Duplicates(input));
    [HttpGet("customers/{id:guid}")]
    public Task<IActionResult> Detail(Guid id) => Execute(false, () => service.Detail(id));
    [HttpPatch("customers/{id:guid}")]
    public Task<IActionResult> Update(Guid id, [FromBody] Contact input) => Execute(true, () => service.Update(id, input));
    [HttpPost("customers/{id:guid}/archive")]
    public Task<IActionResult> Archive(Guid id, [FromBody] Revision input) => Execute(true, () => service.Change(id, input, "archive"));
    [HttpPost("customers/{id:guid}/restore")]
    public Task<IActionResult> Restore(Guid id, [FromBody] Revision input) => Execute(true, () => service.Change(id, input, "restore"));
    [HttpPatch("customers/{id:guid}/assignment")]
    public Task<IActionResult> Assign(Guid id, [FromBody] Revision input) => Execute(true, () => service.Change(id, input, "assign"));
    [HttpGet("customers/{id:guid}/requirements")]
    public Task<IActionResult> Requirements(Guid id, [FromQuery] Filters input) => Execute(false, () => service.Requirements(id, input));
    [HttpPost("customers/{id:guid}/requirements")]
    public Task<IActionResult> AddRequirement(Guid id, [FromBody] RequirementInput input) => Execute(true, () => service.Requirement(id, input));
    [HttpPatch("customers/{id:guid}/requirements/{key:guid}")]
    public Task<IActionResult> UpdateRequirement(Guid id, Guid key, [FromBody] RequirementInput input) => Execute(true, () => service.Requirement(id, input, key));
    [HttpDelete("customers/{id:guid}/requirements/{key:guid}")]
    public Task<IActionResult> RemoveRequirement(Guid id, Guid key, [FromBody] Revision input) => Execute(true, () => service.Requirement(id, null, key, input.Version));
    [HttpGet("customers/{id:guid}/activities")]
    public Task<IActionResult> Activities(Guid id, [FromQuery] Filters input) => Execute(false, () => service.Activities(id, input));
    [HttpPost("customers/{id:guid}/activities/notes")]
    public Task<IActionResult> Note(Guid id, [FromBody] NoteInput input) => Execute(true, () => service.Note(id, input));
    [HttpGet("follow-ups")]
    public Task<IActionResult> FollowUps([FromQuery] Filters input) => Execute(false, () => service.FollowUps(input));
    [HttpGet("customers/{id:guid}/follow-ups")]
    public Task<IActionResult> CustomerFollowUps(Guid id, [FromQuery] Filters input) => Execute(false, () => service.FollowUps(input, id));
    [HttpPost("customers/{id:guid}/follow-ups")]
    public Task<IActionResult> Schedule(Guid id, [FromBody] FollowInput input) => Execute(true, () => service.Follow(id, input));
    [HttpPatch("customers/{id:guid}/follow-ups/{key:guid}")]
    public Task<IActionResult> Reschedule(Guid id, Guid key, [FromBody] FollowInput input) => Execute(true, () => service.Follow(id, input, key));
    [HttpPost("customers/{id:guid}/follow-ups/{key:guid}/complete")]
    public Task<IActionResult> Complete(Guid id, Guid key, [FromBody] Revision input) => Execute(true, () => service.Follow(id, null, key, input, "Completed"));
    [HttpPost("customers/{id:guid}/follow-ups/{key:guid}/cancel")]
    public Task<IActionResult> Cancel(Guid id, Guid key, [FromBody] Revision input) => Execute(true, () => service.Follow(id, null, key, input, "Cancelled"));
}
