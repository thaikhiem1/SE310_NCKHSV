using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NckhManagement.Api.Services.Kanban;

namespace NckhManagement.Api.Controllers;

/// <summary>Kanban của đề tài đang thực hiện. Quyền chi tiết do <see cref="KanbanPolicy"/> và <see cref="KanbanService"/> kiểm tra.</summary>
[Route("api/kanban")]
public sealed class KanbanController(KanbanService service, KanbanProgressService progress) : GroupResearchControllerBase
{
    /// <summary>Đề tài đã bắt đầu thực hiện của người đăng nhập (sinh viên: của nhóm, GVHD: các đề tài hướng dẫn).</summary>
    [HttpGet("topics")]
    public Task<IActionResult> Topics(CancellationToken ct) => Run(async () => Ok(await service.TopicsAsync(Actor, Role, ct)));

    [HttpGet("topics/{topicId:int}/board")]
    public Task<IActionResult> Board(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.BoardAsync(topicId, Actor, Role, ct)));

    /// <summary>Tóm tắt tiến độ theo sprint và theo thành viên (căn cứ chấm điểm quá trình của GVHD).</summary>
    [HttpGet("topics/{topicId:int}/summary")]
    public Task<IActionResult> Summary(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.SummaryAsync(topicId, Actor, Role, ct)));

    // ----- Khoa theo dõi tiến độ (chỉ đọc) và xuất Excel -----

    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("progress/filters")]
    public Task<IActionResult> ProgressFilters(CancellationToken ct) => Run(async () => Ok(await progress.FiltersAsync(Role, ct)));

    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("progress")]
    public Task<IActionResult> Progress([FromQuery] KanbanProgressQuery query, CancellationToken ct) =>
        Run(async () => Ok(await progress.ListAsync(query, Role, ct)));

    /// <summary>Xuất xlsx các nhóm khớp bộ lọc. Có <c>maDeTai</c> thì chỉ xuất nhóm đó.</summary>
    [Authorize(Roles = "Khoa,Admin")]
    [HttpGet("progress/export")]
    public Task<IActionResult> ExportProgress([FromQuery] KanbanProgressQuery query, CancellationToken ct) => Run(async () =>
    {
        var (content, name) = await progress.ExportAsync(query, Actor, Role, ct);
        return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    });

    // ----- Milestone -----

    [Authorize(Roles = "GiangVien")]
    [HttpPost("topics/{topicId:int}/milestones")]
    public Task<IActionResult> CreateMilestone(int topicId, [FromBody] MilestoneRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.CreateMilestoneAsync(topicId, request, Actor, Role, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpPut("milestones/{milestoneId:int}")]
    public Task<IActionResult> UpdateMilestone(int milestoneId, [FromBody] MilestoneRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.UpdateMilestoneAsync(milestoneId, request, Actor, Role, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpDelete("milestones/{milestoneId:int}")]
    public Task<IActionResult> DeleteMilestone(int milestoneId, CancellationToken ct) =>
        Run(async () => Ok(await service.DeleteMilestoneAsync(milestoneId, Actor, Role, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpPost("milestones/{milestoneId:int}/close")]
    public Task<IActionResult> CloseMilestone(int milestoneId, CancellationToken ct) =>
        Run(async () => Ok(await service.CloseMilestoneAsync(milestoneId, Actor, Role, ct)));

    // ----- Sprint -----

    [Authorize(Roles = "SinhVien")]
    [HttpPost("topics/{topicId:int}/sprints")]
    public Task<IActionResult> CreateSprint(int topicId, [FromBody] SprintRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.CreateSprintAsync(topicId, request, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPut("sprints/{sprintId:int}")]
    public Task<IActionResult> UpdateSprint(int sprintId, [FromBody] SprintRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.UpdateSprintAsync(sprintId, request, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("sprints/{sprintId:int}/start")]
    public Task<IActionResult> StartSprint(int sprintId, CancellationToken ct) =>
        Run(async () => Ok(await service.StartSprintAsync(sprintId, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpPost("sprints/{sprintId:int}/end")]
    public Task<IActionResult> EndSprint(
        int sprintId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] EndSprintRequest? request, CancellationToken ct) =>
        Run(async () => Ok(await service.EndSprintAsync(sprintId, request, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien")]
    [HttpDelete("sprints/{sprintId:int}")]
    public Task<IActionResult> DeleteSprint(int sprintId, CancellationToken ct) =>
        Run(async () => Ok(await service.DeleteSprintAsync(sprintId, Actor, Role, ct)));

    // ----- Task -----

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost("sprints/{sprintId:int}/tasks")]
    public Task<IActionResult> CreateTask(int sprintId, [FromBody] TaskRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.CreateTaskAsync(sprintId, request, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPut("tasks/{taskId:int}")]
    public Task<IActionResult> UpdateTask(int taskId, [FromBody] TaskRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.UpdateTaskAsync(taskId, request, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpPost("tasks/{taskId:int}/move")]
    public Task<IActionResult> MoveTask(int taskId, [FromBody] MoveTaskRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.MoveTaskAsync(taskId, request, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien,GiangVien")]
    [HttpDelete("tasks/{taskId:int}")]
    public Task<IActionResult> DeleteTask(int taskId, CancellationToken ct) =>
        Run(async () => Ok(await service.DeleteTaskAsync(taskId, Actor, Role, ct)));

    // ----- Bình luận -----

    [HttpGet("tasks/{taskId:int}/comments")]
    public Task<IActionResult> Comments(int taskId, CancellationToken ct) =>
        Run(async () => Ok(await service.CommentsAsync(taskId, Actor, Role, ct)));

    [Authorize(Roles = "SinhVien,GiangVien,Khoa")]
    [HttpPost("tasks/{taskId:int}/comments")]
    public Task<IActionResult> AddComment(int taskId, [FromBody] CommentRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.AddCommentAsync(taskId, request, Actor, Role, ct)));

    [Authorize(Roles = "GiangVien")]
    [HttpPost("comments/{commentId:int}/hide")]
    public Task<IActionResult> HideComment(int commentId, [FromBody] HideCommentRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.HideCommentAsync(commentId, request, Actor, Role, ct)));
}
