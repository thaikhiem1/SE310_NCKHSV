using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Services.TopicRegistrations;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Authorize(Roles = "SinhVien")]
[Route("api/groups/leader")]
public sealed class StudentGroupsController(StudentGroupEligibilityService groups) : ControllerBase
{
    private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetLeaderGroups(CancellationToken ct) =>
        Ok(await groups.GetLeaderGroupsAsync(ActorId, ct));

    [HttpGet("supervisors")]
    public async Task<IActionResult> GetActiveSupervisors(CancellationToken ct) =>
        Ok(await groups.GetActiveLecturersAsync(ct));
}
