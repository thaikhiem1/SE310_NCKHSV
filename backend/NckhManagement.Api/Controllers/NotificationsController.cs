using NckhManagement.Api.Models.DTOs.Responses;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.Notifications;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Services.Notifications;

namespace NckhManagement.Api.Controllers;

[ApiController, Route("api/v1/notifications"), NotificationAccess]
public sealed class NotificationsController(NotificationService service) : ControllerBase
{
    private NguoiDung CurrentUser => (NguoiDung)HttpContext.Items["NotificationUser"]!;

    [HttpGet("me")]
    public ActionResult<NotificationCurrentUser> Me() => Ok(new NotificationCurrentUser(
        CurrentUser.MaNguoiDung, CurrentUser.HoTen, CurrentUser.VaiTroHeThong.ToString()));

    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationItem>>> List([FromQuery] NotificationQuery query,
        CancellationToken ct) => Ok(await service.GetInboxAsync(CurrentUser.MaNguoiDung, query, ct));

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct) =>
        Ok(new { count = await service.CountUnreadAsync(CurrentUser.MaNguoiDung, ct) });

    [HttpGet("{id:long}")]
    public async Task<ActionResult<NotificationItem>> Get(long id, CancellationToken ct)
    {
        var item = await service.GetAsync(CurrentUser.MaNguoiDung, id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPatch("{id:long}/read")]
    public async Task<IActionResult> Read(long id, CancellationToken ct) =>
        await service.MarkReadAsync(CurrentUser.MaNguoiDung, id, ct) ? NoContent() : NotFound();

    [HttpPatch("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct) =>
        Ok(new { updatedCount = await service.MarkAllReadAsync(CurrentUser.MaNguoiDung, ct) });
}
