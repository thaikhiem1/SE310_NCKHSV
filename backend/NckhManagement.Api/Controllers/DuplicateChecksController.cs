using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.DuplicateChecks;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.DuplicateChecks;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Route("api/v1/duplicate-checks")]
public sealed class DuplicateChecksController(IDuplicateCheckService checks) : ControllerBase
{
    private int ActorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Kiểm tra thử khi đang nhập: chỉ tính và trả kết quả, không ghi gì vào database.</summary>
    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost]
    public Task<IActionResult> Check([FromBody] CheckDuplicateRequest request, CancellationToken ct) => Run(async () =>
    {
        var source = User.IsInRole("GiangVien") ? nameof(NguonDeXuat.GV_DeXuat) : nameof(NguonDeXuat.SV_DeXuat);
        var input = new DuplicateCheckInput(
            request.MaDot, request.TenDeTai, request.MoTa, request.MucTieu, request.MaDeTai, source);
        return Ok(await checks.CheckAsync(input, ct));
    });

    /// <summary>Xem kết quả đã lưu của một phiên bản đề tài.</summary>
    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    [HttpGet("versions/{maPhienBan:int}")]
    public Task<IActionResult> GetStored(int maPhienBan, CancellationToken ct) => Run(async () =>
    {
        var isReviewer = User.IsInRole("Khoa") || User.IsInRole("Admin");
        return Ok(await checks.GetStoredAsync(maPhienBan, ActorId, isReviewer, ct));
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
    }
}
