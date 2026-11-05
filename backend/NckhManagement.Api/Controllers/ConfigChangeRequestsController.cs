using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Models.DTOs.ConfigChangeRequests;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.ConfigChangeRequests;
using NckhManagement.Api.Services.Registrations;
using Npgsql;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Khoa")]
[Route("api/config-change-requests")]
public sealed class ConfigChangeRequestsController(ConfigChangeRequestService requests) : ControllerBase
{
    private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string? ClientIp
    {
        get
        {
            var remote = HttpContext.Connection.RemoteIpAddress;
            return remote is null ? null : (remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote).ToString();
        }
    }

    [HttpGet]
    public Task<IActionResult> List([FromQuery] TrangThaiYeuCau? trangThai, [FromQuery] int? maDot,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Run(async () =>
        {
            if (page < 1 || pageSize < 1 || pageSize > 50) return BadRequest(new { message = "Trang phải ≥ 1; pageSize từ 1 đến 50." });
            return Ok(await requests.ListAsync(trangThai, maDot, page, pageSize, ct));
        });

    [HttpGet("{id:int}")]
    public Task<IActionResult> Get(int id, CancellationToken ct) =>
        Run(async () => Ok(await requests.GetDetailAsync(id, ct)));

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateConfigChangeRequest request, CancellationToken ct) => Run(async () =>
    {
        var result = await requests.CreateAsync(request, ActorId, ClientIp, ct);
        return CreatedAtAction(nameof(Get), new { id = result.MaYeuCau }, result);
    });

    [Authorize(Roles = "Khoa")]
    [HttpPost("{id:int}/approve")]
    public Task<IActionResult> Approve(int id, [FromBody] DecideConfigChangeRequest request, CancellationToken ct) =>
        Run(async () => Ok(await requests.ApproveAsync(id, request.GhiChu, ActorId, ClientIp, ct)));

    [Authorize(Roles = "Khoa")]
    [HttpPost("{id:int}/reject")]
    public Task<IActionResult> Reject(int id, [FromBody] DecideConfigChangeRequest request, CancellationToken ct) =>
        Run(async () => Ok(await requests.RejectAsync(id, request.GhiChu, ActorId, ClientIp, ct)));

    private async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (RegistrationProblem ex)
        {
            if (ex.Errors is { Count: > 0 })
                return StatusCode(ex.Status, new ValidationProblemDetails(ex.Errors)
                { Status = ex.Status, Title = ex.Message });
            return StatusCode(ex.Status, new { message = ex.Message });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && IsConflict(pg.SqlState))
        {
            return Conflict(new { message = "Dữ liệu bị trùng hoặc đã thay đổi đồng thời. Vui lòng tải lại." });
        }
        catch (PostgresException ex) when (IsConflict(ex.SqlState))
        {
            return Conflict(new { message = "Dữ liệu bị trùng hoặc đã thay đổi đồng thời. Vui lòng tải lại." });
        }
    }

    private static bool IsConflict(string sqlState) => sqlState is "23505" or "40001" or "40P01";
}
