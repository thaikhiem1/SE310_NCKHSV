using NckhManagement.Api.Models.DTOs.Responses;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.Notifications;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Services.Notifications;

namespace NckhManagement.Api.Controllers;

[ApiController, Route("api/v1/notifications/templates"), NotificationAccess(adminOnly: true)]
public sealed class NotificationTemplatesController(NotificationService service) : ControllerBase
{
    private int ActorId => ((NguoiDung)HttpContext.Items["NotificationUser"]!).MaNguoiDung;

    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationTemplateItem>>> List(
        [FromQuery] NotificationQuery query, CancellationToken ct) => Ok(await service.GetTemplatesAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<NotificationTemplateItem>> Get(int id, CancellationToken ct) =>
        Ok(await service.GetTemplateAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<NotificationTemplateItem>> Create(NotificationTemplateRequest request,
        CancellationToken ct)
    {
        var item = await service.SaveTemplateAsync(null, request, ActorId, ct);
        return CreatedAtAction(nameof(Get), new { id = item.MaMau }, item);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<NotificationTemplateItem>> Update(int id,
        NotificationTemplateRequest request, CancellationToken ct) =>
        Ok(await service.SaveTemplateAsync(id, request, ActorId, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await service.DeleteTemplateAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/preview")]
    public async Task<ActionResult<RenderedNotification>> Preview(int id, RenderNotificationRequest request,
        CancellationToken ct) => Ok(await service.PreviewAsync(id, request, ct));

    [HttpPost("send")]
    public async Task<ActionResult<IReadOnlyList<NotificationSendItem>>> Send(SendNotificationRequest request,
        CancellationToken ct) => Ok(await service.SendAsync(request, ct));

    [HttpGet("recipients")]
    public async Task<ActionResult<IReadOnlyList<NotificationRecipient>>> Recipients(
        [FromQuery, StringLength(100)] string? search, CancellationToken ct) =>
        Ok(await service.GetRecipientsAsync(search, ct));
}
