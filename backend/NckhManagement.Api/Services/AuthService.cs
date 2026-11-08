using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.Requests;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Helpers;
using NckhManagement.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace NckhManagement.Api.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent);
    Task LogoutAsync(Guid sessionId);
}

public class AuthService : IAuthService
{
    private const int MaxUserAgentLength = 512;

    private readonly AppDbContext _context;
    private readonly JwtTokenService _tokens;

    public AuthService(AppDbContext context, JwtTokenService tokens)
    {
        _context = context;
        _tokens = tokens;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent)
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

        var issuedAt = DateTimeOffset.UtcNow;
        var expiresAt = issuedAt.Add(_tokens.AccessTokenLifetime);
        var session = new PhienDangNhap
        {
            MaPhien = Guid.NewGuid(),
            MaNguoiDung = user.MaNguoiDung,
            ThoiGianTao = issuedAt,
            ThoiGianHetHan = expiresAt,
            DiaChiIP = ipAddress,
            UserAgent = userAgent is { Length: > MaxUserAgentLength } ? userAgent[..MaxUserAgentLength] : userAgent
        };
        _context.PhienDangNhaps.Add(session);
        await _context.SaveChangesAsync();

        return new LoginResponse
        {
            UserId = user.MaNguoiDung,
            FullName = user.HoTen,
            Email = user.Email,
            Khoa = user.Khoa,
            Role = user.VaiTroHeThong,
            RedirectUrl = redirectUrl,
            AccessToken = _tokens.CreateAccessToken(user, session.MaPhien, issuedAt, expiresAt),
            ExpiresAt = expiresAt
        };
    }

    public async Task LogoutAsync(Guid sessionId)
    {
        var session = await _context.PhienDangNhaps
            .FirstOrDefaultAsync(s => s.MaPhien == sessionId && s.ThoiGianThuHoi == null);

        if (session is null)
        {
            return;
        }

        session.ThoiGianThuHoi = DateTimeOffset.UtcNow;
        await _context.SaveChangesAsync();
    }
}
