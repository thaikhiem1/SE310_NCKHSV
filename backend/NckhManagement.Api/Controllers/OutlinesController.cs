using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.Outlines;

namespace NckhManagement.Api.Controllers;

[Route("api/outlines")]
public sealed class OutlinesController(OutlineSubmissionService service, OutlineSupervisorService supervisor) : GroupResearchControllerBase
{
    /// <summary>Đề cương của nhóm hiện tại của sinh viên đăng nhập.</summary>
    [Authorize(Roles = "SinhVien")]
    [HttpGet("mine")]
    public Task<IActionResult> Mine(CancellationToken ct) => Run(async () => Ok(await service.MineAsync(Actor, ct)));

    [HttpGet("topics/{topicId:int}")]
    public Task<IActionResult> View(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ViewAsync(topicId, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("topics/{topicId:int}/submit")]
    [RequestSizeLimit(OutlineFilePolicy.MaxBytes + 1024 * 1024)]
    public Task<IActionResult> Submit(int topicId, IFormFile? file, CancellationToken ct) => Run(async () =>
    {
        if (file is null) return BadRequest(new { message = "Chưa chọn file đề cương." });
        await using var stream = file.OpenReadStream();
        return Ok(await service.SubmitAsync(topicId, file.FileName, stream, Actor, Role, ct));
    });

    /// <summary>Đề tài đang chờ GVHD đăng nhập kiểm tra đề cương.</summary>
    [Authorize(Roles = "GiangVien")]
    [HttpGet("supervisor/pending")]
    public Task<IActionResult> Pending(CancellationToken ct) =>
        Run(async () => Ok(await supervisor.PendingAsync(Actor, Role, ct)));

    /// <summary>GVHD kiểm tra đề cương: đạt chuyển Khoa phân công GVPB, chưa đạt trả về nhóm (bắt buộc nhận xét).</summary>
    [Authorize(Roles = "GiangVien")]
    [HttpPost("topics/{topicId:int}/supervisor-review")]
    public Task<IActionResult> SupervisorReview(int topicId, [FromBody] OutlineReviewRequest request, CancellationToken ct) =>
        Run(async () => Ok(await supervisor.ReviewAsync(topicId, request.Dat, request.NhanXet, Actor, Role, ct)));

    [HttpGet("documents/{documentId:int}/file")]
    public Task<IActionResult> Download(int documentId, [FromQuery] bool original, CancellationToken ct) => Run(async () =>
    {
        var (file, name) = await service.DownloadAsync(documentId, original, Actor, Role, ct);
        return File(file.Content, original ? "application/octet-stream" : "application/pdf", name);
    });
}
