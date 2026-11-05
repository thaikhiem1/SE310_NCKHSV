using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.Requests;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Helpers;
using Microsoft.EntityFrameworkCore;

namespace NckhManagement.Api.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;

    public AuthService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.IdNumber) || string.IsNullOrWhiteSpace(request.Password))
        {
            return null;
        }

        var user = await _context.NguoiDungs
            .FirstOrDefaultAsync(u => u.MaSo == request.IdNumber);

        if (user == null || user.DaKhoa || user.DaXoa)
        {
            return null;
        }

        // Verify password hash using BCrypt
        if (!PasswordHashHelper.VerifyPassword(request.Password, user.PasswordHash))
        {
            return null;
        }

        // Determine redirect URL based on role
        string redirectUrl = user.VaiTroHeThong switch
        {
            VaiTroHeThong.SinhVien => "/SinhVien",
            VaiTroHeThong.GiangVien => "/GiangVien",
            VaiTroHeThong.Khoa => "/Khoa",
            VaiTroHeThong.Admin => "/Admin",
            _ => "/"
        };

        return new LoginResponse
        {
            UserId = user.MaNguoiDung,
            FullName = user.HoTen,
            Email = user.Email,
            Role = user.VaiTroHeThong,
            RedirectUrl = redirectUrl
        };
    }
}
