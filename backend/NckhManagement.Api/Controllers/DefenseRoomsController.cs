using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Services.DefenseScheduling;

namespace NckhManagement.Api.Controllers;

[Route("api/research-operations/defense/rooms")]
public sealed class DefenseRoomsController(DefenseResourceService service) : GroupResearchControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Get([FromQuery] int? page, CancellationToken ct) =>
        Run(async () => page.HasValue
            ? Ok(await service.RoomPageAsync(page.Value, ct))
            : Ok(await service.RoomsAsync(ct)));

    [HttpPost]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Create([FromBody] CreateRoomRequest request, CancellationToken ct) =>
        Run(async () => StatusCode(201, await service.CreateRoomAsync(request, ct)));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Update(int id, [FromBody] UpdateRoomRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.UpdateRoomAsync(id, request, ct)));

    [HttpGet("slots")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Slots([FromQuery] int roundId, [FromQuery] int? page,
        CancellationToken ct) =>
        Run(async () => page.HasValue
            ? Ok(await service.SlotPageAsync(roundId, page.Value, ct))
            : Ok(await service.SlotsAsync(roundId, ct)));

    [HttpPost("slots")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> CreateSlot([FromBody] CreateRoomSlotRequest request, CancellationToken ct) =>
        Run(async () => StatusCode(201, await service.CreateSlotAsync(request, ct)));

    [HttpDelete("slots/{id:int}")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> DeleteSlot(int id, CancellationToken ct) => Run(async () =>
    {
        await service.DeleteSlotAsync(id, ct);
        return NoContent();
    });
}
