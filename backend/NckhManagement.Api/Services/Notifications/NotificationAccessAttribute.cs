using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Notifications;

// Độc lập với scheme JWT/SSO của nhóm UC01–03; chỉ dùng principal đã xác thực.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class NotificationAccessAttribute(bool adminOnly = false) : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var claim = http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? http.User.FindFirstValue("sub");
        if (http.User.Identity?.IsAuthenticated != true || !int.TryParse(claim, out var id))
        {
            context.Result = new UnauthorizedObjectResult(new { message = "Vui lòng đăng nhập để sử dụng thông báo." });
            return;
        }
        var db = http.RequestServices.GetRequiredService<AppDbContext>();
        var user = await db.NguoiDungs.AsNoTracking().SingleOrDefaultAsync(x =>
            x.MaNguoiDung == id && !x.DaKhoa && !x.DaXoa, http.RequestAborted);
        if (user is null || (adminOnly && user.VaiTroHeThong != VaiTroHeThong.Admin))
        {
            context.Result = new ObjectResult(new { message = "Bạn không có quyền thực hiện thao tác này." }) { StatusCode = 403 };
            return;
        }
        http.Items["NotificationUser"] = user;
        await next();
    }
}
