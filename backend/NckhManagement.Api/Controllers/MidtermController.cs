using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.Midterm;

namespace NckhManagement.Api.Controllers;

/// <summary>Báo cáo giữa kỳ (UC-24): sinh viên nộp, GVHD duyệt, Khoa xem. Không tính điểm.</summary>
[Route("api/midterm")]
public sealed class MidtermController(MidtermService service) : GroupResearchControllerBase
{
    // Báo cáo (20 MB) cộng source code (50 MB) cộng phần thông tin kèm theo.
    private const long RequestLimit = 80L * 1024 * 1024;

    [Authorize(Roles = "SinhVien")]
    [HttpGet("mine")]
    public Task<IActionResult> Mine(CancellationToken ct) => Run(async () => Ok(await service.MineAsync(Actor, ct)));

    [HttpGet("topics/{topicId:int}")]
    public Task<IActionResult> View(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ViewAsync(topicId, Actor, Role, ct)));

    /// <param name="file">Báo cáo PDF hoặc DOCX (bắt buộc).</param>
    /// <param name="sourceCode">File source code .zip (tùy chọn, tối đa 50 MB).</param>
    /// <param name="links">Chuỗi JSON: mảng {url, nhan}, tối đa 5 liên kết https (tùy chọn).</param>
    [Authorize(Roles = "SinhVien")]
    [HttpPost("topics/{topicId:int}/submit")]
    [RequestSizeLimit(RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = RequestLimit)]
    public Task<IActionResult> Submit(
        int topicId, IFormFile? file, IFormFile? sourceCode, [FromForm] string? links, CancellationToken ct) => Run(async () =>
    {
        if (file is null) return BadRequest(new { message = "Chưa chọn file báo cáo giữa kỳ." });
        await using var report = file.OpenReadStream();
        await using var zip = sourceCode?.OpenReadStream();
        var view = await service.SubmitAsync(topicId, new MidtermUpload(file.FileName, report),
            sourceCode is null || zip is null ? null : new MidtermUpload(sourceCode.FileName, zip), links, Actor, Role, ct);
        return Ok(view);
    });

    [Authorize(Roles = "GiangVien")]
    [HttpGet("supervisor/topics")]
    public Task<IActionResult> SupervisorTopics(CancellationToken ct) =>
        Run(async () => Ok(await service.SupervisorListAsync(Actor, Role, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpPost("topics/{topicId:int}/review")]
    public Task<IActionResult> Review(int topicId, [FromBody] MidtermReviewRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.ReviewAsync(topicId, request.KetQua, request.NhanXet, Actor, Role, ct)));

    /// <param name="kind">bao-cao (PDF), ban-goc (DOCX) hoặc source (zip).</param>
    [HttpGet("documents/{documentId:int}/file")]
    public Task<IActionResult> Download(int documentId, [FromQuery] string kind, CancellationToken ct) => Run(async () =>
    {
        var (file, name) = await service.DownloadAsync(documentId, kind, Actor, Role, ct);
        return File(file.Content, kind == "bao-cao" ? "application/pdf" : "application/octet-stream", name);
    });
}
