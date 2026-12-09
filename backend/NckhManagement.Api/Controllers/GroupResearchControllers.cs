using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Models.DTOs.GroupResearch;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.GroupResearch;
using NckhManagement.Api.Services.Registrations;
using Npgsql;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
public abstract class GroupResearchControllerBase : ControllerBase
{
    protected int Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id :
        throw new RegistrationProblem(401, "Phiên đăng nhập thiếu định danh người dùng.");
    protected VaiTroHeThong Role => Enum.TryParse<VaiTroHeThong>(User.FindFirstValue(ClaimTypes.Role), out var role)
        ? role : throw new RegistrationProblem(403, "Vai trò không hợp lệ.");

    protected async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (RegistrationProblem error)
        {
            return StatusCode(error.Status, new { message = error.Message });
        }
        catch (ScheduleConflictException error)
        {
            return StatusCode(422, new { message = error.Message, errors = error.Conflicts });
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException p &&
            p.SqlState is "23505" or "23503" or "40001" or "40P01")
        {
            return Conflict(new { message = "Thông tin đã thay đổi hoặc bị trùng. Vui lòng tải lại và thử lại." });
        }
        catch (PostgresException error) when (error.SqlState is "23505" or "23503" or "40001" or "40P01")
        {
            return Conflict(new { message = "Thông tin đã thay đổi hoặc bị trùng. Vui lòng tải lại và thử lại." });
        }
    }
}

[Route("api/students")]
public sealed class StudentLookupController(GroupResearchService service) : GroupResearchControllerBase
{
    [Authorize(Roles = "SinhVien")]
    [HttpGet]
    public Task<IActionResult> Search([FromQuery] string? query, CancellationToken ct) =>
        Run(async () => Ok(await service.SearchStudentsAsync(query, ct)));
}

[Route("api/groups")]
public sealed class GroupsController(GroupResearchService service) : GroupResearchControllerBase
{
    [HttpGet("rounds")]
    public Task<IActionResult> Rounds([FromQuery] bool includeAll, CancellationToken ct) => Run(async () =>
    {
        if (includeAll && (Role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin))
            return Ok(await service.AllRoundsAsync(ct));
        return Ok(await service.ActiveRoundsAsync(ct));
    });

    [HttpGet]
    public Task<IActionResult> List([FromQuery] int? roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.GroupsAsync(Actor, Role, roundId, ct)));

    [HttpGet("{groupId:int}")]
    public Task<IActionResult> Get(int groupId, CancellationToken ct) => Run(async () =>
    {
        await service.EnsureGroupReadAsync(groupId, Actor, Role, ct);
        return Ok(await service.ViewAsync(groupId, ct));
    });

    [HttpGet("{groupId:int}/members")]
    public Task<IActionResult> Members(int groupId, CancellationToken ct) => Run(async () =>
    {
        await service.EnsureGroupReadAsync(groupId, Actor, Role, ct);
        return Ok((await service.ViewAsync(groupId, ct)).ThanhVien);
    });

    [Authorize(Roles = "SinhVien")]
    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateGroupRequest request, CancellationToken ct) =>
        Run(async () => StatusCode(201, await service.CreateGroupAsync(request, Actor, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{groupId:int}/invitations")]
    public Task<IActionResult> Invite(int groupId, [FromBody] InviteMemberRequest request, CancellationToken ct) => Run(async () =>
    {
        await service.InviteAsync(groupId, request, Actor, ct);
        return StatusCode(201, new { message = "Đã gửi lời mời." });
    });

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{groupId:int}/invitations/by-student-code")]
    public Task<IActionResult> InviteByCode(int groupId, [FromBody] InviteStudentCodeRequest request, CancellationToken ct) => Run(async () =>
    {
        await service.InviteByStudentCodeAsync(groupId, request.MaSo, Actor, ct);
        return StatusCode(201, new { message = "Đã gửi lời mời tới sinh viên." });
    });

    [Authorize(Roles = "SinhVien")]
    [HttpDelete("{groupId:int}/invitations/{invitationId:int}")]
    public Task<IActionResult> CancelInvitation(int groupId, int invitationId, CancellationToken ct) => Run(async () =>
    {
        await service.CancelPendingInvitationAsync(groupId, invitationId, Actor, ct);
        return NoContent();
    });

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{groupId:int}/validate-eligibility")]
    public Task<IActionResult> Check(int groupId, [FromBody] EligibilityRequest request, CancellationToken ct) => Run(async () =>
    {
        var group = await service.ViewAsync(groupId, ct);
        if (group.MaTruongNhom != Actor && request.MaSinhVien != Actor)
            return Forbid();
        return Ok(await service.EligibilityAsync(group.MaDot, request.MaSinhVien, ct));
    });

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{groupId:int}/leave-requests")]
    public Task<IActionResult> Leave(int groupId, [FromBody] LeaveGroupRequest request, CancellationToken ct) => Run(async () =>
    {
        await service.RequestChangeAsync(groupId, "RoiNhom", Actor, request.LyDo, Actor, ct);
        return StatusCode(201, new { message = "Đã gửi yêu cầu rời nhóm đến Khoa." });
    });

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{groupId:int}/member-change-requests")]
    public Task<IActionResult> Change(int groupId, [FromBody] ChangeMemberRequest request, CancellationToken ct) => Run(async () =>
    {
        await service.RequestChangeAsync(groupId, request.LoaiThayDoi, request.MaSinhVien, request.LyDo, Actor, ct);
        return StatusCode(201, new { message = "Đã gửi yêu cầu thay đổi nhóm đến Khoa." });
    });

    [HttpGet("{groupId:int}/history")]
    public Task<IActionResult> History(int groupId, CancellationToken ct) =>
        Run(async () => Ok(await service.HistoryAsync(groupId, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpDelete("{groupId:int}")]
    public Task<IActionResult> Delete(int groupId, CancellationToken ct) => Run(async () =>
    {
        await service.RemoveGroupAsync(groupId, Actor, ct);
        return NoContent();
    });
}

[Route("api/group-invitations")]
public sealed class GroupInvitationsController(GroupResearchService service) : GroupResearchControllerBase
{
    [Authorize(Roles = "SinhVien")]
    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct) =>
        Run(async () => Ok(await service.InvitationsAsync(Actor, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{invitationId:int}/accept")]
    public Task<IActionResult> Accept(int invitationId, CancellationToken ct) => Run(async () =>
    {
        await service.DecideInvitationAsync(invitationId, true, Actor, ct);
        return Ok(new { message = "Đã tham gia nhóm." });
    });

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{invitationId:int}/reject")]
    public Task<IActionResult> Reject(int invitationId, CancellationToken ct) => Run(async () =>
    {
        await service.DecideInvitationAsync(invitationId, false, Actor, ct);
        return Ok(new { message = "Đã từ chối lời mời." });
    });
}

[Route("api/supervisors")]
public sealed class SupervisorsController(GroupResearchService service) : GroupResearchControllerBase
{
    [HttpGet]
    public Task<IActionResult> List([FromQuery] int roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.SupervisorsAsync(roundId, ct)));

    [HttpGet("{lecturerId:int}/capacity")]
    public Task<IActionResult> Capacity(int lecturerId, [FromQuery] int roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.CapacityAsync(lecturerId, roundId, ct)));
}

[Route("api/topic-proposals")]
public sealed class TopicProposalsController(GroupResearchService service) : GroupResearchControllerBase
{
    [HttpGet]
    public Task<IActionResult> List(CancellationToken ct) =>
        Run(async () => Ok(await service.ProposalsAsync(Actor, Role, ct)));

    [HttpGet("{topicId:int}")]
    public Task<IActionResult> Get(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ProposalAsync(topicId, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateProposalRequest request, CancellationToken ct) =>
        Run(async () => StatusCode(201, await service.CreateProposalAsync(request, Actor, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{topicId:int}/release")]
    public Task<IActionResult> Release(int topicId, CancellationToken ct) => Run(async () =>
    {
        await service.ReleaseTopicAsync(topicId, Actor, ct);
        return NoContent();
    });

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{topicId:int}/cancel-rejected-registration")]
    public Task<IActionResult> CancelRejectedRegistration(int topicId, CancellationToken ct) => Run(async () =>
    {
        await service.CancelRejectedPostedRegistrationAsync(topicId, Actor, ct);
        return NoContent();
    });

    [Authorize(Roles = "SinhVien")]
    [HttpPatch("{topicId:int}")]
    public Task<IActionResult> Revise(int topicId, [FromBody] ReviseProposalRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.ReviseAsync(topicId, request, Actor, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{topicId:int}/submit")]
    public Task<IActionResult> Submit(int topicId, [FromBody] SubmitProposalRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.SubmitAsync(topicId, request, Actor, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpPost("{topicId:int}/supervisor-decision")]
    public Task<IActionResult> Decide(int topicId, [FromBody] SupervisorDecisionRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.DecideSupervisorAsync(topicId, request, Actor, ct)));

    [Authorize(Roles = "Khoa")]
    [HttpPost("{topicId:int}/faculty-decision")]
    public Task<IActionResult> DecideFaculty(int topicId, [FromBody] FacultyDecisionRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.DecideFacultyAsync(topicId, request, Actor, ct)));

    [Authorize(Roles = "Khoa")]
    [HttpPost("faculty-batch-approve")]
    public Task<IActionResult> BatchApproveFaculty([FromBody] FacultyBatchApproveRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.BatchApproveFacultyAsync(request, Actor, ct)));

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost("{topicId:int}/resubmissions")]
    public Task<IActionResult> ResubmitToFaculty(int topicId, [FromBody] ResubmitProposalRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.ResubmitToFacultyAsync(topicId, request, Actor, Role, ct)));

    [HttpGet("{topicId:int}/versions")]
    public Task<IActionResult> Versions(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ProposalVersionsAsync(topicId, Actor, Role, ct)));

    [HttpGet("{topicId:int}/history")]
    public Task<IActionResult> History(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ProposalHistoryAsync(topicId, Actor, Role, ct)));
}

[Route("api/topics")]
public sealed class FacultyTopicsController(GroupResearchService service) : GroupResearchControllerBase
{
    [Authorize(Roles = "Khoa")]
    [HttpPost("{topicId:int}/faculty-decision")]
    public Task<IActionResult> DecideFaculty(int topicId, [FromBody] FacultyDecisionRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.DecideFacultyAsync(topicId, request, Actor, ct)));

    [Authorize(Roles = "Khoa")]
    [HttpPost("faculty-batch-approve")]
    public Task<IActionResult> BatchApproveFaculty([FromBody] FacultyBatchApproveRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.BatchApproveFacultyAsync(request, Actor, ct)));

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost("{topicId:int}/resubmissions")]
    public Task<IActionResult> ResubmitToFaculty(int topicId, [FromBody] ResubmitProposalRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.ResubmitToFacultyAsync(topicId, request, Actor, Role, ct)));

    [HttpGet("{topicId:int}/versions")]
    public Task<IActionResult> Versions(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ProposalVersionsAsync(topicId, Actor, Role, ct)));

    [HttpGet("{topicId:int}/approval-history")]
    public Task<IActionResult> ApprovalHistory(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.ProposalHistoryAsync(topicId, Actor, Role, ct)));
}

[Route("api/topics/posted")]
public sealed class PostedTopicsController(GroupResearchService service) : GroupResearchControllerBase
{
    [HttpGet]
    public Task<IActionResult> List([FromQuery] int? roundId, CancellationToken ct) =>
        Run(async () => Ok(await service.PostedTopicsAsync(roundId, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("{topicId:int}/registrations")]
    public Task<IActionResult> Register(int topicId, [FromBody] RegisterPostedTopicRequest request, CancellationToken ct) =>
        Run(async () => StatusCode(201, await service.RegisterPostedTopicAsync(topicId, request, Actor, ct)));
}
