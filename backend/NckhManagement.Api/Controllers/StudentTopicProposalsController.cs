using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Models.DTOs.TopicRegistrations;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Services.TopicRegistrations;
using Npgsql;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Route("api/groups/{maNhom:int}/topics")]
public sealed class StudentTopicProposalsController(StudentTopicProposalService proposals) : ControllerBase
{
    private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string? ClientIp
    {
        get
        {
            var address = HttpContext.Connection.RemoteIpAddress;
            return address is null ? null : (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString();
        }
    }

    [Authorize(Roles = "SinhVien")]
    [HttpPost("proposals")]
    public Task<IActionResult> Create(
        int maNhom, [FromBody] CreateStudentTopicProposalRequest request, CancellationToken ct) =>
        Run(async () => StatusCode(StatusCodes.Status201Created,
            await proposals.CreateAsync(maNhom, request, ActorId, ClientIp, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPut("proposals/{maDeTai:int}")]
    public Task<IActionResult> Update(
        int maNhom, int maDeTai, [FromBody] UpdateStudentTopicProposalRequest request, CancellationToken ct) =>
        Run(async () => Ok(await proposals.UpdateAsync(maNhom, maDeTai, request, ActorId, ClientIp, ct)));

    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    [HttpGet("current")]
    public Task<IActionResult> GetCurrent(int maNhom, CancellationToken ct) =>
        Run(async () => Ok(await proposals.GetCurrentAsync(maNhom, ActorId, ct)));

    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    [HttpGet("proposals/{maDeTai:int}/versions")]
    public Task<IActionResult> GetVersions(int maNhom, int maDeTai, CancellationToken ct) =>
        Run(async () => Ok(await proposals.GetVersionsAsync(maNhom, maDeTai, ActorId, ct)));

    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    [HttpGet("proposals/{maDeTai:int}/versions/compare")]
    public Task<IActionResult> CompareVersions(
        int maNhom, int maDeTai, [FromQuery] int from, [FromQuery] int to, CancellationToken ct) =>
        Run(async () => Ok(await proposals.CompareVersionsAsync(maNhom, maDeTai, from, to, ActorId, ct)));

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
            return Conflict(new { message = "Dữ liệu đã thay đổi đồng thời. Vui lòng tải lại và thử lại." });
        }
        catch (PostgresException ex) when (IsConflict(ex.SqlState))
        {
            return Conflict(new { message = "Dữ liệu đã thay đổi đồng thời. Vui lòng tải lại và thử lại." });
        }
    }

    private static bool IsConflict(string sqlState) => sqlState is "23505" or "40001" or "40P01";
}
