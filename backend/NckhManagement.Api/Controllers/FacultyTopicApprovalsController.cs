using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.TopicApprovals;
using NckhManagement.Api.Services.TopicApprovals;

namespace NckhManagement.Api.Controllers;

[Route("api/faculty/topic-approvals")]
[Authorize(Roles = "Khoa")]
public sealed class FacultyTopicApprovalsController(TopicApprovalService service) : GroupResearchControllerBase
{
    [HttpGet]
    public Task<IActionResult> List(
        [FromQuery] int? roundId,
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken ct) =>
        Run(async () => Ok(await service.ListAsync(roundId, status, search, Actor, ct)));

    [HttpGet("{topicId:int}")]
    public Task<IActionResult> Detail(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.DetailAsync(topicId, Actor, ct)));

    [HttpPost("{topicId:int}/approve")]
    public Task<IActionResult> Approve(
        int topicId,
        [FromBody] FacultyApproveTopicRequest? request,
        CancellationToken ct) =>
        Run(async () => Ok(await service.ApproveAsync(topicId, request, Actor, ct)));

    [HttpPost("{topicId:int}/request-revision")]
    public Task<IActionResult> RequestRevision(
        int topicId,
        [FromBody] FacultyReasonRequest request,
        CancellationToken ct) =>
        Run(async () => Ok(await service.RequestRevisionAsync(topicId, request, Actor, ct)));

    [HttpPost("{topicId:int}/reject")]
    public Task<IActionResult> Reject(
        int topicId,
        [FromBody] FacultyReasonRequest request,
        CancellationToken ct) =>
        Run(async () => Ok(await service.RejectAsync(topicId, request, Actor, ct)));

    [HttpPost("{topicId:int}/decision")]
    public Task<IActionResult> Decide(
        int topicId,
        [FromBody] FacultyTopicDecisionRequest request,
        CancellationToken ct) =>
        Run(async () => Ok(await service.DecideAsync(topicId, request, Actor, ct)));

    [HttpPost("batch-approve")]
    public Task<IActionResult> BatchApprove(
        [FromBody] FacultyTopicBatchApproveRequest request,
        CancellationToken ct) =>
        Run(async () => Ok(await service.BatchApproveAsync(request, Actor, ct)));
}
