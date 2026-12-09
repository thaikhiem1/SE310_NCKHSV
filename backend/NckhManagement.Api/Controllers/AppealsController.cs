using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.DefenseResults;
using NckhManagement.Api.Services.Completion;
using NckhManagement.Api.Services.DefenseResults;
using NckhManagement.Api.Services.Files;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Controllers;

/// <summary>
/// API Phúc khảo / Khiếu nại điểm (UC-40: SV13, K13, GV13).
/// </summary>
[Route("api/appeals")]
public sealed class AppealsController(
    AppealService service,
    IFileStorage storage) : GroupResearchControllerBase
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [HttpGet]
    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    public Task<IActionResult> List([FromQuery] int? roundId, [FromQuery] string? status, CancellationToken ct) =>
        Run(async () => Ok(await service.ListAsync(Actor, Role, roundId, status, ct)));

    [HttpGet("{appealId:int}")]
    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    public Task<IActionResult> Detail(int appealId, CancellationToken ct) =>
        Run(async () => Ok(await service.DetailAsync(appealId, Actor, Role, ct)));

    [HttpPost]
    [Authorize(Roles = "SinhVien")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 30 * 1024 * 1024)]
    public Task<IActionResult> Submit([FromForm] string payload, IFormFile? file, CancellationToken ct) => Run(async () =>
    {
        CreateAppealRequest req;
        try { req = JsonSerializer.Deserialize<CreateAppealRequest>(payload, Json) ?? throw new JsonException(); }
        catch (JsonException) { throw new RegistrationProblem(422, "Dữ liệu yêu cầu phúc khảo không hợp lệ."); }
        var created = await service.SubmitAsync(Actor, req, file, ct);
        return StatusCode(201, created);
    });

    [HttpPost("{appealId:int}/assign")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Assign(int appealId, [FromBody] AssignAppealRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.AssignAsync(appealId, Actor, request, ct)));

    [HttpPost("{appealId:int}/respond")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> Respond(int appealId, [FromBody] RespondAppealRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.RespondAsync(appealId, Actor, request, ct)));

    [HttpPost("{appealId:int}/decide")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Decide(int appealId, [FromBody] DecideAppealRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.DecideAsync(appealId, Actor, request, ct)));

    [HttpGet("{appealId:int}/evidence")]
    [Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
    public Task<IActionResult> DownloadEvidence(int appealId, CancellationToken ct) => Run(async () =>
    {
        var (path, isFile) = await service.GetEvidenceForDownloadAsync(appealId, Actor, Role, ct);
        if (!isFile)
        {
            if (!CompletionPolicy.IsSafeLink(path))
                throw new RegistrationProblem(422, "Liên kết minh chứng không hợp lệ.");
            return Ok(new { url = path });
        }

        var stored = await storage.GetAsync(path, ct);
        var fileName = Path.GetFileName(path);
        var contentType = fileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
            ? "application/pdf"
            : stored.ContentType;
        return File(stored.Content, contentType, fileName);
    });
}
