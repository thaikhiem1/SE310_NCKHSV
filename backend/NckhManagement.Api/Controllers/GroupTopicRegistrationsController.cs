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
[Authorize(Roles = "SinhVien")]
[Route("api/groups/{maNhom:int}/topics")]
public sealed class GroupTopicRegistrationsController(TopicRegistrationService registrations) : ControllerBase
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

    [HttpPost("registration")]
    public Task<IActionResult> Register(
        int maNhom, [FromBody] RegisterGroupTopicRequest request, CancellationToken ct) =>
        Run(async () => StatusCode(StatusCodes.Status201Created,
            await registrations.RegisterAsync(maNhom, request.MaDeTai, ActorId, ClientIp, ct)));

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
