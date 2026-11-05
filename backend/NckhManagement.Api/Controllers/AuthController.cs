using Microsoft.AspNetCore.Mvc;
using NckhManagement.Api.Models.DTOs.Requests;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Services;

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
    /// Returns user info and redirect URL based on role.
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdNumber) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ErrorResponse
            {
                Message = "Tài khoản và mật khẩu không được để trống"
            });
        }

        var result = await _authService.LoginAsync(request);

        if (result == null)
        {
            return Unauthorized(new ErrorResponse
            {
                Message = "Tài khoản hoặc mật khẩu không chính xác, hoặc tài khoản đã bị khóa"
            });
        }

        return Ok(result);
    }
}
