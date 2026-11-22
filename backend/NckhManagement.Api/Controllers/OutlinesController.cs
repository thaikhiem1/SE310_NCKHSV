using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.Outlines;

namespace NckhManagement.Api.Controllers;

[Route("api/outlines")]
public sealed class OutlinesController(OutlineSubmissionService service, OutlineSupervisorService supervisor, OutlineReviewerService reviewer, OutlineFacultyService faculty, OutlineExecutionService execution) : GroupResearchControllerBase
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

    /// <summary>CNĐT nộp liên kết Drive/Git; lưu metadata phiên bản, không sao chép file bên ngoài.</summary>
    [Authorize(Roles = "SinhVien")]
    [HttpPost("topics/{topicId:int}/submit-link")]
    public Task<IActionResult> SubmitLink(int topicId, [FromBody] OutlineLinkRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.SubmitLinkAsync(topicId, request.Url, Actor, Role, ct)));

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

    /// <summary>Khoa: đề tài cần phân công hoặc đổi GVPB.</summary>
    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("faculty/assignments")]
    public Task<IActionResult> Assignments(CancellationToken ct) =>
        Run(async () => Ok(await reviewer.AssignmentsAsync(Role, ct)));

    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("topics/{topicId:int}/reviewer-candidates")]
    public Task<IActionResult> Candidates(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await reviewer.CandidatesAsync(topicId, Role, ct)));

    [Authorize(Roles = "Khoa")]
    [HttpPost("topics/{topicId:int}/assign-reviewer")]
    public Task<IActionResult> Assign(int topicId, [FromBody] AssignReviewerRequest request, CancellationToken ct) => Run(async () =>
    {
        await reviewer.AssignAsync(topicId, request.MaGiangVien, request.LyDo, Actor, Role, ct);
        return NoContent();
    });

    /// <summary>GVPB: đề tài đang chờ mình phản biện đề cương.</summary>
    [Authorize(Roles = "GiangVien")]
    [HttpGet("reviewer/pending")]
    public Task<IActionResult> ReviewerPending(CancellationToken ct) =>
        Run(async () => Ok(await reviewer.PendingAsync(Actor, Role, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpPost("topics/{topicId:int}/reviewer-review")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(OutlineFilePolicy.MaxBytes + 1024 * 1024)]
    public Task<IActionResult> ReviewerReview(int topicId, [FromForm] string? ketQua, [FromForm] string? nhanXet, IFormFile? file, CancellationToken ct) =>
        Run(async () =>
        {
            await using var stream = file?.OpenReadStream();
            return Ok(await reviewer.ReviewAsync(topicId, ketQua, nhanXet, file?.FileName, stream, Actor, Role, ct));
        });

    /// <summary>Khoa: đề cương đã có kết quả GVPB, chờ xác nhận.</summary>
    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("faculty/results")]
    public Task<IActionResult> FacultyResults(CancellationToken ct) =>
        Run(async () => Ok(await faculty.PendingAsync(Role, ct)));

    /// <summary>Khoa xác nhận kết quả: Đạt chuyển xác nhận thực hiện, Không đạt kết thúc đề tài (bắt buộc lý do).</summary>
    [Authorize(Roles = "Khoa")]
    [HttpPost("topics/{topicId:int}/faculty-confirm")]
    public Task<IActionResult> FacultyConfirm(int topicId, [FromBody] FacultyConfirmRequest request, CancellationToken ct) =>
        Run(async () => Ok(await faculty.ConfirmAsync(topicId,
            request.KetQua ?? (request.Dat is true ? OutlinePolicy.ResultPass :
                request.Dat is false ? OutlinePolicy.ResultFail : null),
            request.NhanXet, Actor, Role, ct)));

    /// <summary>Sinh viên: đề tài của nhóm đang chờ xác nhận thực hiện.</summary>
    [Authorize(Roles = "SinhVien")]
    [HttpGet("execution/mine")]
    public Task<IActionResult> ExecutionMine(CancellationToken ct) => Run(async () => Ok(await execution.MineAsync(Actor, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpGet("execution/supervisor")]
    public Task<IActionResult> ExecutionSupervisor(CancellationToken ct) =>
        Run(async () => Ok(await execution.SupervisorAsync(Actor, Role, ct)));

    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("faculty/executions")]
    public Task<IActionResult> FacultyExecutions(CancellationToken ct) =>
        Run(async () => Ok(await execution.FacultyAsync(Role, ct)));

    /// <summary>Chủ nhiệm hoặc GVHD xác nhận thực hiện. Đủ cả hai thì đề tài sang Đang thực hiện.</summary>
    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost("topics/{topicId:int}/confirm-execution")]
    public Task<IActionResult> ConfirmExecution(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await execution.ConfirmAsync(topicId, Actor, Role, ct)));

    [Authorize(Roles = "Khoa")]
    [HttpPost("topics/{topicId:int}/remind-execution")]
    public Task<IActionResult> RemindExecution(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await execution.RemindAsync(topicId, Actor, Role, ct)));

    [HttpGet("documents/{documentId:int}/file")]
    public Task<IActionResult> Download(int documentId, [FromQuery] bool original, CancellationToken ct) => Run(async () =>
    {
        var (file, name) = await service.DownloadAsync(documentId, original, Actor, Role, ct);
        return File(file.Content, original ? "application/octet-stream" : "application/pdf", name);
    });
}
