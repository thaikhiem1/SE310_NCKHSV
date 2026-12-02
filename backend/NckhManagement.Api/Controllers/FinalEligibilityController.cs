using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.FinalReport;

namespace NckhManagement.Api.Controllers;

/// <summary>Xét điều kiện bảo vệ (UC-30): Khoa theo dõi, gia hạn từng đề tài hoặc xác định không đủ điều kiện; Admin chỉ xem.</summary>
[Route("api/final-reports/faculty")]
public sealed class FinalEligibilityController(FinalEligibilityService service) : GroupResearchControllerBase
{
    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("eligibility")]
    public Task<IActionResult> List([FromQuery] int roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.ListAsync(roundId, Role, ct)));

    /// <summary>Gia hạn hạn nộp báo cáo (<c>BaoCaoCuoiKy</c>) hoặc hạn chấm (<c>ChamGVHD</c>, <c>ChamGVPB</c>) cho một đề tài.</summary>
    [Authorize(Roles = "Khoa")]
    [HttpPost("topics/{topicId:int}/extend")]
    public Task<IActionResult> Extend(int topicId, [FromBody] ExtendRequest request, CancellationToken ct) => Run(async () =>
    {
        await service.ExtendAsync(topicId, request.Moc, request.HanMoi, request.LyDo, Actor, Role, ct);
        return Ok(new { message = "Đã gia hạn." });
    });

    [Authorize(Roles = "Khoa")]
    [HttpPost("topics/{topicId:int}/declare-ineligible")]
    public Task<IActionResult> DeclareIneligible(int topicId, [FromBody] DeclareIneligibleRequest request, CancellationToken ct) => Run(async () =>
    {
        await service.DeclareIneligibleAsync(topicId, request.LyDo, Actor, Role, ct);
        return Ok(new { message = "Đã xác định đề tài không đủ điều kiện bảo vệ." });
    });
}
