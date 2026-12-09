using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.TopicExceptions;
using NckhManagement.Api.Services.TopicExceptions;

namespace NckhManagement.Api.Controllers;

// UC-14 / ISS-28: API gửi, tra cứu, xem chi tiết, phê duyệt và từ chối yêu cầu ngoại lệ sau khóa.
[Route("api")]
public sealed class TopicExceptionsController(TopicExceptionService service) : GroupResearchControllerBase
{
    [HttpGet("topic-exception-requests/my-topics")]
    public Task<IActionResult> MyLockedTopics(
        [FromQuery] int? roundId,
        CancellationToken ct) =>
        Run(async () => Ok(await service.MyLockedTopicsAsync(Actor, Role, roundId, ct)));

    [HttpGet("topic-exception-requests")]
    public Task<IActionResult> List(
        [FromQuery] int? roundId,
        [FromQuery] int? topicId,
        [FromQuery] string? kind,
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken ct) =>
        Run(async () => Ok(await service.ListAsync(roundId, topicId, kind, status, search, Actor, Role, ct)));

    [HttpGet("topic-exception-requests/{requestId:int}")]
    public Task<IActionResult> Detail(int requestId, CancellationToken ct) =>
        Run(async () => Ok(await service.DetailAsync(requestId, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost("topic-exception-requests")]
    public Task<IActionResult> Create(
        [FromBody] CreateTopicExceptionRequest request,
        CancellationToken ct) =>
        Run(async () => StatusCode(201, await service.CreateAsync(request.MaDeTai, request, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost("topics/{topicId:int}/exception-requests")]
    public Task<IActionResult> CreateForTopic(
        int topicId,
        [FromBody] CreateTopicExceptionRequest request,
        CancellationToken ct) =>
        Run(async () => StatusCode(201, await service.CreateAsync(topicId, request, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost("topics/{topicId:int}/withdrawal-requests")]
    public Task<IActionResult> CreateWithdrawalForTopic(
        int topicId,
        [FromBody] CreateWithdrawalExceptionRequest request,
        CancellationToken ct) =>
        Run(async () =>
        {
            var kind = string.Equals(request.LoaiRut?.Trim(), TopicExceptionPolicy.KindLeaveGroup, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(request.LoaiRut?.Trim(), TopicExceptionPolicy.LegacyLeaveGroup, StringComparison.OrdinalIgnoreCase)
                ? TopicExceptionPolicy.KindLeaveGroup
                : TopicExceptionPolicy.KindWithdrawTopic;

            var mapped = new CreateTopicExceptionRequest(
                MaDeTai: topicId,
                LoaiNgoaiLe: kind,
                LyDo: request.LyDo,
                MaSinhVienCu: request.MaSinhVien);

            return StatusCode(201, await service.CreateAsync(topicId, mapped, Actor, Role, ct));
        });

    [Authorize(Roles = "Khoa")]
    [HttpPost("topic-exception-requests/{requestId:int}/approve")]
    public Task<IActionResult> Approve(
        int requestId,
        [FromBody] ApproveTopicExceptionRequest? request,
        CancellationToken ct) =>
        Run(async () => Ok(await service.ApproveAsync(requestId, request, Actor, ct)));

    [Authorize(Roles = "Khoa")]
    [HttpPost("topic-exception-requests/{requestId:int}/reject")]
    public Task<IActionResult> Reject(
        int requestId,
        [FromBody] RejectTopicExceptionRequest request,
        CancellationToken ct) =>
        Run(async () => Ok(await service.RejectAsync(requestId, request, Actor, ct)));
}
