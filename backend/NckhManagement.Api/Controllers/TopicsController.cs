using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Models.DTOs.Topics;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Services.Topics;
using Npgsql;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Route("api/topics")]
public sealed class TopicsController(TopicService topics) : ControllerBase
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

    [Authorize(Roles = "GiangVien")]
    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateTopicRequest request, CancellationToken ct) => Run(async () =>
    {
        var result = await topics.CreateAsync(request, ActorId, ClientIp, ct);
        return CreatedAtAction(nameof(GetMine), new { id = result.MaDeTai }, result);
    });

    [Authorize(Roles = "GiangVien")]
    [HttpPut("{id:int}")]
    public Task<IActionResult> Update(int id, [FromBody] UpdateTopicRequest request, CancellationToken ct) =>
        Run(async () => Ok(await topics.UpdateAsync(id, request, ActorId, ClientIp, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpPost("{id:int}/cancel")]
    public Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        Run(async () => Ok(await topics.CancelAsync(id, ActorId, ClientIp, ct)));

    [Authorize(Roles = "GiangVien,SinhVien")]
    [HttpGet("periods")]
    public Task<IActionResult> Periods(CancellationToken ct) =>
        Run(async () => Ok(await topics.GetPeriodsAsync(ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpGet("mine")]
    public Task<IActionResult> ListMine([FromQuery] MyTopicsQuery query, CancellationToken ct) => Run(async () =>
    {
        var error = TopicValidator.ValidateFilters(query.Page, query.PageSize, trangThaiDuyet: query.TrangThaiDuyet);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(await topics.GetMineAsync(query, ActorId, ct));
    });

    [Authorize(Roles = "GiangVien")]
    [HttpGet("mine/{id:int}")]
    public Task<IActionResult> GetMine(int id, CancellationToken ct) =>
        Run(async () => Ok(await topics.GetOwnDetailAsync(id, ActorId, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpGet("catalogue")]
    public Task<IActionResult> Catalogue([FromQuery] TopicCatalogueQuery query, CancellationToken ct) => Run(async () =>
    {
        var error = TopicValidator.ValidateFilters(query.Page, query.PageSize, query.TrangThai);
        if (error is not null) return BadRequest(new { message = error });
        return Ok(await topics.GetCatalogueAsync(query, ct));
    });

    [Authorize(Roles = "SinhVien")]
    [HttpGet("catalogue/lecturers")]
    public Task<IActionResult> CatalogueLecturers(CancellationToken ct) =>
        Run(async () => Ok(await topics.GetCatalogueLecturersAsync(ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpGet("catalogue/{id:int}")]
    public Task<IActionResult> CatalogueDetail(int id, CancellationToken ct) =>
        Run(async () => Ok(await topics.GetCatalogueDetailAsync(id, ct)));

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
