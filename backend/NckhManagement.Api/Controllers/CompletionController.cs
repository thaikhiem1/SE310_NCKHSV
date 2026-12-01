using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Completion;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Controllers;

[Route("api/completion")]
public sealed class CompletionController(CompletionService service, IFileStorage storage, CompletionArchiveExport archiveExport) : GroupResearchControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    [HttpGet("topics")]
    public Task<IActionResult> List([FromQuery] int? roundId, CancellationToken ct) => Run(async () => Ok(await service.List(Actor, Role, roundId, ct)));
    [HttpGet("archive/{id:int}/detail")]
    [Authorize(Roles = "GiangVien,Khoa,Admin")]
    public Task<IActionResult> ArchiveDetail(int id, CancellationToken ct) => Run(async () => Ok(await service.ArchiveDetail(id, Actor, Role, ct)));
    [HttpGet("topics/{id:int}")]
    public Task<IActionResult> Detail(int id, CancellationToken ct) => Run(async () => Ok(await service.Detail(id, Actor, Role, ct)));
    [HttpPost("topics/{id:int}/submit")]
    [Authorize(Roles = "SinhVien")]
    [RequestSizeLimit(100 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 100 * 1024 * 1024)]
    public Task<IActionResult> Submit(int id, [FromForm] int maHoSo, [FromForm] string payload, CancellationToken ct) => Run(async () =>
    {
        DossierInput input;
        try { input = JsonSerializer.Deserialize<DossierInput>(payload, Json) ?? throw new JsonException(); }
        catch (JsonException) { throw new RegistrationProblem(422, "Dữ liệu hồ sơ không hợp lệ."); }
        await service.Submit(id, Actor, maHoSo, input, Request.Form.Files, ct); return Ok(new { message = "Đã nộp hồ sơ." });
    });
    [HttpPost("topics/{id:int}/supervisor-review")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> SupervisorReview(int id, DecisionInput input, CancellationToken ct) => Run(async () => { await service.Review(id, Actor, false, input, ct); return Ok(); });
    [HttpPost("topics/{id:int}/faculty-review")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> FacultyReview(int id, DecisionInput input, CancellationToken ct) => Run(async () => { await service.Review(id, Actor, true, input, ct); return Ok(); });
    [HttpPost("topics/{id:int}/extend")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Extend(int id, ExtensionInput input, CancellationToken ct) => Run(async () => { await service.Extend(id, Actor, input, ct); return Ok(); });
    [HttpPost("topics/{id:int}/accept")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Accept(int id, DecisionInput input, CancellationToken ct) => Run(async () => { await service.Accept(id, Actor, input, ct); return Ok(); });
    [HttpPost("topics/{id:int}/return-for-supplement")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> ReturnForSupplement(int id, DecisionInput input, CancellationToken ct) => Run(async () => { await service.ReturnForSupplement(id, Actor, input, ct); return Ok(); });
    [HttpPost("topics/{id:int}/fail-overdue")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> FailOverdue(int id, DecisionInput input, CancellationToken ct) => Run(async () => { await service.FailOverdue(id, Actor, input, ct); return Ok(); });
    [HttpPost("topics/{id:int}/complete")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Complete(int id, CancellationToken ct) => Run(async () => { await service.Complete(id, Actor, ct); return Ok(); });
    [HttpGet("bans")]
    [Authorize(Roles = "SinhVien,Khoa,Admin")]
    public Task<IActionResult> Bans(CancellationToken ct) => Run(async () => Ok(await service.Bans(Actor, Role, ct)));
    [HttpPost("bans/{id:int}/exempt")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Exempt(int id, ReasonInput input, CancellationToken ct) => Run(async () => { await service.Exempt(id, Actor, input.LyDo, ct); return Ok(); });
    [HttpGet("topics/{id:int}/export")]
    [Authorize(Roles = "Khoa,Admin")]
    public Task<IActionResult> Export(int id, CancellationToken ct) => Run(async () => File(await archiveExport.Build(id, Actor, Role, ct), "application/zip", $"ho-so-{id}.zip"));
    [HttpGet("topics/{id:int}/documents/{docId:int}")]
    public Task<IActionResult> Download(int id, int docId, CancellationToken ct) => Run(async () =>
    {
        var doc = await service.Document(id, docId, Actor, Role, ct);
        if (doc.KieuNguon == KieuNguonTaiLieu.LienKet)
        {
            if (!CompletionPolicy.IsSafeLink(doc.DuongDan)) throw new RegistrationProblem(422, "Liên kết không hợp lệ.");
            return Ok(new { url = doc.DuongDan });
        }
        var filename = $"{doc.LoaiTaiLieu}-v{doc.PhienBan}";
        try { if (doc.Snapshot != null) { using var json = JsonDocument.Parse(doc.Snapshot); if (json.RootElement.TryGetProperty("fileName", out var name) || json.RootElement.TryGetProperty("tenFile", out name)) filename = Path.GetFileName(name.GetString()) ?? filename; } }
        catch (JsonException) { }
        var stored = await storage.GetAsync(doc.DuongDan, ct);
        return File(stored.Content, filename.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ? "application/pdf" : "application/octet-stream", filename);
    });
}
