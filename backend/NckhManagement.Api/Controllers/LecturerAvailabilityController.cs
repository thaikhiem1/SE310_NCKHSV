using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Services.DefenseScheduling;

namespace NckhManagement.Api.Controllers;

[ApiController]
public sealed class LecturerAvailabilityController(DefenseResourceService service)
    : GroupResearchControllerBase
{
    [HttpGet("api/research-operations/lecturer/availability")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> Mine([FromQuery] int roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.MyAvailabilityAsync(Actor, roundId, ct)));

    [HttpPost("api/research-operations/lecturer/availability")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> Create([FromBody] CreateAvailabilityRequest request,
        CancellationToken ct) =>
        Run(async () => StatusCode(201,
            await service.CreateAvailabilityAsync(Actor, request, ct)));

    [HttpDelete("api/research-operations/lecturer/availability/{id:int}")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> Delete(int id, CancellationToken ct) => Run(async () =>
    {
        await service.DeleteAvailabilityAsync(Actor, id, ct);
        return NoContent();
    });

    [HttpGet("api/research-operations/faculty/lecturers/availability")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Faculty([FromQuery] int roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.FacultyAvailabilityAsync(roundId, ct)));
}
