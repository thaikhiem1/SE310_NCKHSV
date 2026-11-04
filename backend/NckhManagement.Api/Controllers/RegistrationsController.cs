using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Models.DTOs.Registrations.Management;
using NckhManagement.Api.Models.DTOs.Registrations.Configuration;
using NckhManagement.Api.Services.Registrations;
using Npgsql;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Khoa")]
[Route("api/registrations")]
public sealed class RegistrationsController(RegistrationService registrations) : ControllerBase
{
    private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        Run(async () =>
        {
            if (page < 1 || pageSize < 1 || pageSize > 50) return BadRequest(new { message = "Trang phải ≥ 1; pageSize từ 1 đến 50." });
            var (items, total) = await registrations.ListAsync(page, pageSize, ct);
            return Ok(new { items, total, page, pageSize });
        });

    [HttpGet("{id:int}")]
    public Task<IActionResult> Get(int id, CancellationToken ct) => Run(async () =>
    {
        var item = await registrations.GetAsync(id, ct);
        return item is null ? NotFound(new { message = "Không tìm thấy đợt." }) : Ok(item);
    });

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateRegistrationRequest request, CancellationToken ct) => Run(async () =>
    {
        var result = await registrations.CreateAsync(request, ActorId, ct);
        return CreatedAtAction(nameof(Get), new { id = result.MaDot }, result);
    });

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}")]
    public Task<IActionResult> Update(int id, [FromBody] UpdateRegistrationRequest request, CancellationToken ct) =>
        Run(async () => Ok(await registrations.UpdateAsync(id, request, ActorId, ct)));

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public Task<IActionResult> Delete(int id, CancellationToken ct) => Run(async () =>
    {
        await registrations.DeleteDraftAsync(id, ActorId, ct);
        return NoContent();
    });

    [HttpGet("{id:int}/configuration")]
    public Task<IActionResult> GetConfiguration(int id, CancellationToken ct) =>
        Run(async () => Ok(await registrations.GetWizardAsync(id, ct)));

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:int}/configuration")]
    public Task<IActionResult> SaveConfiguration(int id, [FromBody] RegistrationWizardRequest payload, CancellationToken ct) => Run(async () =>
    {
        await registrations.SaveWizardAsync(id, payload, ActorId, ct);
        return Ok(new { message = "Đã lưu cấu hình thành công." });
    });

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/validate")]
    public Task<IActionResult> Validate(int id, CancellationToken ct) => Run(async () =>
        Ok(await registrations.ValidateAsync(id, ct)));

    [HttpGet("{id:int}/deadlines")]
    public Task<IActionResult> GetDeadlines(int id, CancellationToken ct) => Run(async () =>
        Ok((await registrations.GetWizardAsync(id, ct)).DuLieu?.MocThoiGian ?? []));

    [HttpGet("{id:int}/rubrics")]
    public Task<IActionResult> GetRubrics(int id, CancellationToken ct) => Run(async () =>
        Ok((await registrations.GetWizardAsync(id, ct)).DuLieu?.ChamDiem?.Rubric ?? []));

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/activate")]
    public Task<IActionResult> Activate(int id, CancellationToken ct) =>
        Run(async () => Ok(await registrations.ActivateAsync(id, ActorId, ct)));

    [Authorize(Roles = "Admin")]
    [HttpPost("{id:int}/close")]
    public Task<IActionResult> Close(int id, CancellationToken ct) => Run(async () =>
    {
        await registrations.CloseAsync(id, ActorId, ct);
        return Ok(new { maDot = id, trangThai = "KetThuc" });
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
