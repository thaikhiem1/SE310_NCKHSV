using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.DefenseResults;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Completion;
using NckhManagement.Api.Services.DefenseResults;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Controllers;

/// <summary>
/// API phân hệ Bảo vệ, Chấm điểm Hội đồng, Tổng hợp &amp; Công bố kết quả,
/// Biên bản &amp; Chỉnh sửa sau bảo vệ, Bảo vệ lại (UC-34..UC-39).
/// </summary>
[Route("api/defense-results")]
public sealed class DefenseResultsController(
    DefenseScoringService service,
    IFileStorage storage) : GroupResearchControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // ---- GV10, GV11, GV12: Phiên bảo vệ của Hội đồng ----

    [HttpGet("sessions")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> Sessions([FromQuery] int? roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.GetLecturerSessionsAsync(Actor, roundId, ct)));

    [HttpGet("sessions/{sessionId:int}")]
    [Authorize(Roles = "GiangVien,Khoa,Admin")]
    public Task<IActionResult> SessionDetail(int sessionId, CancellationToken ct) =>
        Run(async () => Ok(await service.GetDefenseSessionDetailAsync(sessionId, Actor, Role, ct)));

    [HttpPost("sessions/{sessionId:int}/scores")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> SubmitScore(int sessionId, [FromBody] SubmitCouncilScoreRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.SubmitCouncilScoreAsync(sessionId, Actor, request, ct)));

    [HttpPost("sessions/{sessionId:int}/finalize")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> FinalizeScores(int sessionId, [FromBody] FinalizeCouncilScoreRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.FinalizeCouncilScoresAsync(sessionId, Actor, request, ct)));

    [HttpPost("sessions/{sessionId:int}/minutes")]
    [Authorize(Roles = "GiangVien")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 30 * 1024 * 1024)]
    public Task<IActionResult> SaveMinutes(
        int sessionId,
        [FromForm] string? payload,
        IFormFile? file,
        CancellationToken ct) => Run(async () =>
    {
        SaveDefenseMinutesRequest req;
        if (string.IsNullOrWhiteSpace(payload))
        {
            req = new SaveDefenseMinutesRequest(null, null, null, null, null);
        }
        else
        {
            try { req = JsonSerializer.Deserialize<SaveDefenseMinutesRequest>(payload, Json) ?? throw new JsonException(); }
            catch (JsonException) { throw new RegistrationProblem(422, "Dữ liệu biên bản bảo vệ không hợp lệ."); }
        }
        var doc = await service.SaveDefenseMinutesAsync(sessionId, Actor, req, file, ct);
        return Ok(new { document = doc, message = "Đã lưu biên bản và thông tin chỉnh sửa sau bảo vệ." });
    });

    [HttpPost("sessions/{sessionId:int}/confirm-edit")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> ConfirmPostDefenseEdit(
        int sessionId,
        [FromBody] ConfirmPostDefenseEditRequest request,
        CancellationToken ct) =>
        Run(async () => Ok(await service.ConfirmPostDefenseEditAsync(sessionId, Actor, request, ct)));

    // ---- K12: Tổng hợp điểm, Công bố kết quả, Xuất PDF & Bảo vệ lại ----

    [HttpGet("rounds/{roundId:int}/scoreboard")]
    [Authorize(Roles = "Khoa,Admin")]
    public Task<IActionResult> RoundScoreboard(int roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.GetRoundScoreboardAsync(roundId, ct)));

    [HttpPost("topics/{topicId:int}/recalculate")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Recalculate(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.RecalculateTopicSummaryAsync(topicId, Actor, ct)));

    [HttpPost("rounds/{roundId:int}/publish")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Publish(int roundId, [FromBody] PublishResultsRequest? request, CancellationToken ct) =>
        Run(async () => Ok(await service.PublishRoundResultsAsync(roundId, Actor, request, ct)));

    [HttpGet("rounds/{roundId:int}/export-pdf")]
    [Authorize(Roles = "Khoa,Admin")]
    public Task<IActionResult> ExportRoundPdf(int roundId, CancellationToken ct) => Run(async () =>
    {
        var (bytes, fileName) = await service.ExportRoundScoreboardPdfAsync(roundId, Actor, ct);
        return File(bytes, "application/pdf", fileName);
    });

    [HttpGet("topics/{topicId:int}/export-pdf")]
    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    public Task<IActionResult> ExportTopicPdf(int topicId, CancellationToken ct) => Run(async () =>
    {
        var (bytes, fileName) = await service.ExportTopicScoreboardPdfAsync(topicId, Actor, Role, ct);
        return File(bytes, "application/pdf", fileName);
    });

    [HttpPost("topics/{topicId:int}/retake")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> ApproveRetake(int topicId, [FromBody] RetakeDefenseRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.ApproveRetakeDefenseAsync(topicId, Actor, request, ct)));

    // ---- SV11, SV12 & S04: Kết quả & Chỉnh sửa sau bảo vệ ----

    [HttpGet("student/results")]
    [Authorize(Roles = "SinhVien")]
    public Task<IActionResult> StudentResults(CancellationToken ct) =>
        Run(async () => Ok(await service.GetStudentResultsAsync(Actor, ct)));

    [HttpGet("topics/{topicId:int}/result")]
    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    public Task<IActionResult> TopicResult(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.GetTopicResultAsync(topicId, Actor, Role, ct)));

    [HttpGet("student/post-defense-edits")]
    [Authorize(Roles = "SinhVien")]
    public Task<IActionResult> StudentPostDefenseEdits(CancellationToken ct) =>
        Run(async () => Ok(await service.GetStudentPostDefenseEditsAsync(Actor, ct)));

    [HttpPost("sessions/{sessionId:int}/submit-edit")]
    [Authorize(Roles = "SinhVien")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 30 * 1024 * 1024)]
    public Task<IActionResult> SubmitPostDefenseEdit(
        int sessionId,
        [FromForm] string? payload,
        IFormFile? file,
        CancellationToken ct) => Run(async () =>
    {
        SubmitPostDefenseEditRequest req;
        if (string.IsNullOrWhiteSpace(payload))
        {
            req = new SubmitPostDefenseEditRequest(null, null, null);
        }
        else
        {
            try { req = JsonSerializer.Deserialize<SubmitPostDefenseEditRequest>(payload, Json) ?? throw new JsonException(); }
            catch (JsonException) { throw new RegistrationProblem(422, "Dữ liệu nộp bản chỉnh sửa không hợp lệ."); }
        }
        var doc = await service.SubmitPostDefenseEditAsync(sessionId, Actor, req, file, ct);
        return StatusCode(201, new { document = doc, message = "Đã nộp bản chỉnh sửa sau bảo vệ." });
    });

    [HttpGet("documents/{docId:int}")]
    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    public Task<IActionResult> DownloadDocument(int docId, CancellationToken ct) => Run(async () =>
    {
        var doc = await service.GetDefenseDocumentForDownloadAsync(docId, Actor, Role, ct);
        if (doc.KieuNguon == KieuNguonTaiLieu.LienKet)
        {
            if (!CompletionPolicy.IsSafeLink(doc.DuongDan))
                throw new RegistrationProblem(422, "Liên kết tài liệu không hợp lệ.");
            return Ok(new { url = doc.DuongDan });
        }

        var fileName = $"{doc.LoaiTaiLieu}-v{doc.PhienBan}";
        try
        {
            if (doc.Snapshot is not null)
            {
                using var parsed = JsonDocument.Parse(doc.Snapshot);
                if (parsed.RootElement.TryGetProperty("fileName", out var nameProp) && nameProp.GetString() is { Length: > 0 } rawName)
                    fileName = Path.GetFileName(rawName);
            }
        }
        catch (JsonException) { }

        var stored = await storage.GetAsync(doc.DuongDan, ct);
        var contentType = fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
            ? "application/pdf"
            : stored.ContentType;
        return File(stored.Content, contentType, fileName);
    });
}
