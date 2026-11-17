using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Services.Kanban;

namespace NckhManagement.Api.Controllers;

/// <summary>Kanban của đề tài đang thực hiện. Quyền chi tiết do <see cref="KanbanPolicy"/> và <see cref="KanbanService"/> kiểm tra.</summary>
[Route("api/kanban")]
public sealed class KanbanController(KanbanService service) : GroupResearchControllerBase
{
    /// <summary>Đề tài đang thực hiện của người đăng nhập (sinh viên: của nhóm, GVHD: các đề tài hướng dẫn).</summary>
    [HttpGet("topics")]
    public Task<IActionResult> Topics(CancellationToken ct) => Run(async () => Ok(await service.TopicsAsync(Actor, Role, ct)));

    [HttpGet("topics/{topicId:int}/board")]
    public Task<IActionResult> Board(int topicId, CancellationToken ct) =>
        Run(async () => Ok(await service.BoardAsync(topicId, Actor, Role, ct)));

    // ----- Milestone -----

    [HttpPost("topics/{topicId:int}/milestones")]
    public Task<IActionResult> CreateMilestone(int topicId, [FromBody] MilestoneRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.CreateMilestoneAsync(topicId, request, Actor, Role, ct)));

    [HttpPut("milestones/{milestoneId:int}")]
    public Task<IActionResult> UpdateMilestone(int milestoneId, [FromBody] MilestoneRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.UpdateMilestoneAsync(milestoneId, request, Actor, Role, ct)));

    [HttpDelete("milestones/{milestoneId:int}")]
    public Task<IActionResult> DeleteMilestone(int milestoneId, CancellationToken ct) =>
        Run(async () => Ok(await service.DeleteMilestoneAsync(milestoneId, Actor, Role, ct)));

    [HttpPost("milestones/{milestoneId:int}/close")]
    public Task<IActionResult> CloseMilestone(int milestoneId, CancellationToken ct) =>
        Run(async () => Ok(await service.CloseMilestoneAsync(milestoneId, Actor, Role, ct)));

    // ----- Sprint -----

    [HttpPost("topics/{topicId:int}/sprints")]
    public Task<IActionResult> CreateSprint(int topicId, [FromBody] SprintRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.CreateSprintAsync(topicId, request, Actor, Role, ct)));

    [HttpPut("sprints/{sprintId:int}")]
    public Task<IActionResult> UpdateSprint(int sprintId, [FromBody] SprintRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.UpdateSprintAsync(sprintId, request, Actor, Role, ct)));

    [HttpPost("sprints/{sprintId:int}/start")]
    public Task<IActionResult> StartSprint(int sprintId, CancellationToken ct) =>
        Run(async () => Ok(await service.StartSprintAsync(sprintId, Actor, Role, ct)));

    [HttpPost("sprints/{sprintId:int}/end")]
    public Task<IActionResult> EndSprint(int sprintId, CancellationToken ct) =>
        Run(async () => Ok(await service.EndSprintAsync(sprintId, Actor, Role, ct)));

    [HttpDelete("sprints/{sprintId:int}")]
    public Task<IActionResult> DeleteSprint(int sprintId, CancellationToken ct) =>
        Run(async () => Ok(await service.DeleteSprintAsync(sprintId, Actor, Role, ct)));

    // ----- Task -----

    [HttpPost("sprints/{sprintId:int}/tasks")]
    public Task<IActionResult> CreateTask(int sprintId, [FromBody] TaskRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.CreateTaskAsync(sprintId, request, Actor, Role, ct)));

    [HttpPut("tasks/{taskId:int}")]
    public Task<IActionResult> UpdateTask(int taskId, [FromBody] TaskRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.UpdateTaskAsync(taskId, request, Actor, Role, ct)));

    [HttpPost("tasks/{taskId:int}/move")]
    public Task<IActionResult> MoveTask(int taskId, [FromBody] MoveTaskRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.MoveTaskAsync(taskId, request, Actor, Role, ct)));

    [HttpDelete("tasks/{taskId:int}")]
    public Task<IActionResult> DeleteTask(int taskId, CancellationToken ct) =>
        Run(async () => Ok(await service.DeleteTaskAsync(taskId, Actor, Role, ct)));

    // ----- Bình luận -----

    [HttpGet("tasks/{taskId:int}/comments")]
    public Task<IActionResult> Comments(int taskId, CancellationToken ct) =>
        Run(async () => Ok(await service.CommentsAsync(taskId, Actor, Role, ct)));

    [HttpPost("tasks/{taskId:int}/comments")]
    public Task<IActionResult> AddComment(int taskId, [FromBody] CommentRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.AddCommentAsync(taskId, request, Actor, Role, ct)));

    [HttpPost("comments/{commentId:int}/hide")]
    public Task<IActionResult> HideComment(int commentId, [FromBody] HideCommentRequest request, CancellationToken ct) =>
        Run(async () => Ok(await service.HideCommentAsync(commentId, request, Actor, Role, ct)));
}
