using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.Requests;
using NckhManagement.Api.Models.DTOs.Responses;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Helpers;
using NckhManagement.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace NckhManagement.Api.Services;

public sealed record ChangePasswordRequest(string MatKhauHienTai, string MatKhauMoi);

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, string? ipAddress, string? userAgent);
    Task<(bool Ok, string? Error, LoginResponse? Session)> ChangePasswordAsync(
        int userId, Guid? sessionId, ChangePasswordRequest request, string? ipAddress, string? userAgent);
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
            ExpiresAt = expiresAt,
            PhaiDoiMatKhau = user.PhaiDoiMatKhau
        };
    }

    /// <summary>Đổi mật khẩu (hỗ trợ bắt buộc đổi mật khẩu tạm lần đầu) và cấp lại phiên đăng nhập mới.</summary>
    public async Task<(bool Ok, string? Error, LoginResponse? Session)> ChangePasswordAsync(
        int userId, Guid? sessionId, ChangePasswordRequest request, string? ipAddress, string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(request.MatKhauHienTai) || string.IsNullOrWhiteSpace(request.MatKhauMoi))
            return (false, "Vui lòng nhập đầy đủ mật khẩu hiện tại và mật khẩu mới.", null);

        var newPwd = request.MatKhauMoi.Trim();
        if (newPwd.Length < 8 || newPwd.Length > 128)
            return (false, "Mật khẩu mới phải từ 8 đến 128 ký tự.", null);

        var user = await _context.NguoiDungs.FirstOrDefaultAsync(u => u.MaNguoiDung == userId && !u.DaXoa && !u.DaKhoa);
        if (user is null)
            return (false, "Không tìm thấy tài khoản hợp lệ.", null);

        if (!PasswordHashHelper.VerifyPassword(request.MatKhauHienTai, user.PasswordHash))
            return (false, "Mật khẩu hiện tại (hoặc mật khẩu tạm) không chính xác.", null);

        if (request.MatKhauHienTai == newPwd)
            return (false, "Mật khẩu mới không được trùng với mật khẩu hiện tại.", null);

        var now = DateTimeOffset.UtcNow;
        user.PasswordHash = PasswordHashHelper.HashPassword(newPwd);
        user.PhaiDoiMatKhau = false;
        user.NgayCapNhat = now;

        if (sessionId.HasValue)
        {
            var oldSession = await _context.PhienDangNhaps.FirstOrDefaultAsync(s => s.MaPhien == sessionId.Value && s.ThoiGianThuHoi == null);
            if (oldSession is not null) oldSession.ThoiGianThuHoi = now;
        }

        var expiresAt = now.Add(_tokens.AccessTokenLifetime);
        var newSession = new PhienDangNhap
        {
            MaPhien = Guid.NewGuid(),
            MaNguoiDung = user.MaNguoiDung,
            ThoiGianTao = now,
            ThoiGianHetHan = expiresAt,
            DiaChiIP = ipAddress,
            UserAgent = userAgent is { Length: > MaxUserAgentLength } ? userAgent[..MaxUserAgentLength] : userAgent
        };
        _context.PhienDangNhaps.Add(newSession);

        _context.NhatKyHeThongs.Add(new NhatKyHeThong
        {
            MaNguoiDung = user.MaNguoiDung,
            MaThucThe = user.MaNguoiDung,
            LoaiThucThe = "NguoiDung",
            HanhDong = HanhDongNhatKy.Update,
            LyDo = "DoiMatKhau",
            ThoiGian = now
        });

        await _context.SaveChangesAsync();

        var redirectUrl = user.VaiTroHeThong switch
        {
            VaiTroHeThong.SinhVien => "/SinhVien",
            VaiTroHeThong.GiangVien => "/GiangVien",
            VaiTroHeThong.Khoa => "/Khoa",
            VaiTroHeThong.Admin => "/Admin",
            _ => "/"
        };

        return (true, null, new LoginResponse
        {
            UserId = user.MaNguoiDung,
            FullName = user.HoTen,
            Email = user.Email,
            Khoa = user.Khoa,
            Role = user.VaiTroHeThong,
            RedirectUrl = redirectUrl,
            AccessToken = _tokens.CreateAccessToken(user, newSession.MaPhien, now, expiresAt),
            ExpiresAt = expiresAt,
            PhaiDoiMatKhau = false
        });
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
