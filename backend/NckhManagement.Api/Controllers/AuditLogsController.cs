using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Models.DTOs.AuditLogs;
using NckhManagement.Api.Services.AuditLogs;
using NckhManagement.Api.Services.Registrations;
using Npgsql;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Khoa")]
[Route("api/v1/audit-logs")]
public sealed class AuditLogsController(AuditLogService auditLogs) : ControllerBase
{
    private const int MaxPageSize = 100;

    private string? ClientIp
    {
        get
        {
            var remote = HttpContext.Connection.RemoteIpAddress;
            return remote is null ? null : (remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote).ToString();
        }
    }

    [HttpGet]
    public Task<IActionResult> List([FromQuery] AuditLogQuery query, CancellationToken ct) => Run(async () =>
    {
        if (query.Page < 1 || query.PageSize < 1 || query.PageSize > MaxPageSize)
            return BadRequest(new { message = $"Trang phải ≥ 1; pageSize từ 1 đến {MaxPageSize}." });
        return Ok(await auditLogs.ListAsync(query, ct));
    });

    [HttpGet("{id:long}")]
    public Task<IActionResult> Get(long id, CancellationToken ct) =>
        Run(async () => Ok(await auditLogs.GetAsync(id, ct)));

    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateAuditLogRequest request, CancellationToken ct) => Run(async () =>
    {
        var result = await auditLogs.WriteAsync(request, ClientIp, ct);
        return CreatedAtAction(nameof(Get), new { id = result.MaNhatKy }, result);
    });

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
