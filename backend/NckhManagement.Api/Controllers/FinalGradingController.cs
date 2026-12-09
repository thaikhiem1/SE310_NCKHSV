using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.FinalReport;

namespace NckhManagement.Api.Controllers;

/// <summary>
/// Chấm điểm trước bảo vệ (UC-28 GVHD chấm quá trình, UC-29 GVPB chấm báo cáo) và phân công GVPB chấm báo cáo (Khoa).
/// Hai người chấm không thấy điểm của nhau; sinh viên chưa thấy điểm.
/// </summary>
[Route("api/final-reports")]
public sealed class FinalGradingController(FinalGradingService service) : GroupResearchControllerBase
{
    [Authorize(Roles = "GiangVien")]
    [HttpGet("grading/supervisor")]
    public Task<IActionResult> SupervisorList(CancellationToken ct) =>
        Run(async () => Ok(await service.SupervisorListAsync(Actor, Role, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpGet("grading/reviewer")]
    public Task<IActionResult> ReviewerList(CancellationToken ct) =>
        Run(async () => Ok(await service.ReviewerListAsync(Actor, Role, ct)));

    [Authorize(Roles = "GiangVien,Khoa,Admin")]
    [HttpGet("topics/{topicId:int}/grading")]
    public Task<IActionResult> View(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ViewAsync(topicId, Actor, Role, ct)));

    /// <summary>Lưu nháp hoặc chốt điểm của chính người chấm (GVHD hoặc GVPB chấm báo cáo). <c>chot = true</c> thì khóa điểm.</summary>
    [Authorize(Roles = "GiangVien")]
    [HttpPut("topics/{topicId:int}/grading")]
    public Task<IActionResult> Save(int topicId, [FromBody] SaveScoreRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.SaveAsync(topicId, request.DiemSo, request.NhanXet, request.Chot, Actor, Role, ct)));

    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("faculty/reviewer-assignments")]
    public Task<IActionResult> ReviewerAssignments([FromQuery] int? roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.ReviewerAssignmentsAsync(roundId, Role, ct)));

    [Authorize(Roles = "Khoa")]
    [HttpPost("faculty/topics/{topicId:int}/assign-reviewer")]
    public Task<IActionResult> AssignReviewer(int topicId, [FromBody] FinalAssignRequest request, CancellationToken ct) =>
        Run(async () =>
        {
            await service.AssignReviewerAsync(topicId, request.MaGiangVien, request.LyDo, Actor, Role, ct);
            return Ok(new { message = "Đã phân công GVPB chấm báo cáo cuối kỳ." });
        });
}
