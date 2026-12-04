using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.FinalReport;

namespace NckhManagement.Api.Controllers;

/// <summary>Báo cáo cuối kỳ (UC-27) và tài liệu dự án (UC-25): sinh viên nộp, GVHD duyệt, GVPB/Khoa/Admin xem.</summary>
[Route("api/final-reports")]
public sealed class FinalReportsController(FinalReportService service) : GroupResearchControllerBase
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
    /// <param name="sourceCode">File source code .zip; để trống nếu dùng liên kết.</param>
    /// <param name="links">Chuỗi JSON: mảng {url, nhan}, tối đa 5 liên kết https; để trống nếu dùng file .zip.</param>
    /// <param name="linkSnapshot">Mô tả phiên bản hoặc mã commit của liên kết (bắt buộc khi dùng liên kết).</param>
    [Authorize(Roles = "SinhVien")]
    [HttpPost("topics/{topicId:int}/submit")]
    [RequestSizeLimit(RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = RequestLimit)]
    public Task<IActionResult> Submit(
        int topicId, IFormFile? file, IFormFile? sourceCode, [FromForm] string? links, [FromForm] string? linkSnapshot,
        CancellationToken ct) => Run(async () =>
    {
        if (file is null) return BadRequest(new { message = "Chưa chọn file báo cáo cuối kỳ." });
        await using var report = file.OpenReadStream();
        await using var zip = sourceCode?.OpenReadStream();
        var view = await service.SubmitAsync(topicId, new FinalUpload(file.FileName, report),
            sourceCode is null || zip is null ? null : new FinalUpload(sourceCode.FileName, zip), links, linkSnapshot, Actor, Role, ct);
        return Ok(view);
    });

    [Authorize(Roles = "GiangVien")]
    [HttpPost("topics/{topicId:int}/review")]
    public Task<IActionResult> Review(int topicId, [FromBody] FinalReviewRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.ReviewAsync(topicId, request.KetQua, request.NhanXet, Actor, Role, ct)));

    [HttpGet("topics/{topicId:int}/project-documents")]
    public Task<IActionResult> ProjectDocuments(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ProjectDocumentsAsync(topicId, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("topics/{topicId:int}/project-documents")]
    [RequestSizeLimit(30L * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 30L * 1024 * 1024)]
    public Task<IActionResult> AddProjectDocument(
        int topicId, IFormFile? file, [FromForm] string? links, [FromForm] string? linkSnapshot, [FromForm] string? title,
        [FromForm] string? description, CancellationToken ct) => Run(async () =>
    {
        await using var stream = file?.OpenReadStream();
        var view = await service.AddProjectDocumentAsync(topicId,
            file is null || stream is null ? null : new FinalUpload(file.FileName, stream), links, linkSnapshot, title, description,
            Actor, Role, ct);
        return Ok(view);
    });

    /// <param name="kind">bao-cao (PDF) hoặc ban-goc (DOCX) cho báo cáo; bỏ qua với source code và tài liệu dự án.</param>
    [HttpGet("documents/{documentId:int}/file")]
    public Task<IActionResult> Download(int documentId, [FromQuery] string? kind, CancellationToken ct) => Run(async () =>
    {
        var (file, name) = await service.DownloadAsync(documentId, kind, Actor, Role, ct);
        return File(file.Content, ContentTypeOf(name), name);
    });

    private static string ContentTypeOf(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".txt" => "text/plain; charset=utf-8",
        _ => "application/octet-stream"
    };
}
