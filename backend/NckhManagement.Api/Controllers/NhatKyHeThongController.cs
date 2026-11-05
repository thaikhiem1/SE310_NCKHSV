using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using NckhManagement.Api.Models.DTOs.Requests;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Services;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Khoa")]
[Route("api/v1/audit-logs")]
public class NhatKyHeThongController : ControllerBase
{
    private readonly NhatKyHeThongService _service;

    public NhatKyHeThongController(NhatKyHeThongService service)
    {
        _service = service;
    }
    
    [HttpGet]
    public async Task<ActionResult<PagedResult<NhatKyHeThongListItem>>> GetList(
        [FromQuery] NhatKyHeThongQuery query, CancellationToken ct)
    {
        if (query.TuNgay > query.DenNgay)
            return BadRequest(new { message = "tuNgay phải nhỏ hơn hoặc bằng denNgay." });

        return Ok(await _service.GetListAsync(query, ct));
    }

    [HttpPost]
    public async Task<ActionResult<NhatKyHeThongCreated>> Create(
        [FromBody] NhatKyHeThongCreateRequest request, CancellationToken ct)
    {
        // Chỉ lấy IP từ kết nối; không tin header X-Forwarded-For do client tự gửi.
        var remote = HttpContext.Connection.RemoteIpAddress;
        var ip = remote is null ? null : (remote.IsIPv4MappedToIPv6 ? remote.MapToIPv4() : remote).ToString();

        var (created, error) = await _service.WriteAsync(request, ip, ct);
        if (error is not null)
            return BadRequest(new { message = error });

        return CreatedAtAction(nameof(GetById), new { id = created!.MaNhatKy }, created);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<NhatKyHeThongDetail>> GetById(long id, CancellationToken ct)
    {
        var result = await _service.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
