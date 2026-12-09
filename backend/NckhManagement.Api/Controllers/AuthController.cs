using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.Requests;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Security;
using NckhManagement.Api.Services;
using System.Security.Claims;

namespace NckhManagement.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Login with idNumber (MaSo) and password.
    /// Returns user info, redirect URL based on role, and a bearer access token bound to a new session.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdNumber) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ErrorResponse
            {
                Message = "Tài khoản và mật khẩu không được để trống"
            });
        }

        var result = await _authService.LoginAsync(
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString());

        if (result == null)
        {
            return Unauthorized(new ErrorResponse
            {
                Message = "Tài khoản hoặc mật khẩu không chính xác, hoặc tài khoản đã bị khóa"
            });
        }

        return Ok(result);
    }

    /// <summary>Đổi mật khẩu (bắt buộc khi đăng nhập lần đầu bằng mật khẩu tạm) và cấp token mới.</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        Guid? sessionId = Guid.TryParse(User.FindFirstValue(JwtTokenService.SessionClaimName), out var sid) ? sid : null;
        var (ok, error, session) = await _authService.ChangePasswordAsync(
            userId,
            sessionId,
            request,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString());

        if (!ok)
            return BadRequest(new ErrorResponse { Message = error ?? "Đổi mật khẩu thất bại." });

        return Ok(session);
    }

    /// <summary>
    /// Revokes the session bound to the current access token.
    /// </summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        if (Guid.TryParse(User.FindFirstValue(JwtTokenService.SessionClaimName), out var sessionId))
        {
            await _authService.LogoutAsync(sessionId);
        }

        return NoContent();
    }
}
