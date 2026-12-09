using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Helpers;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using Npgsql;

namespace NckhManagement.Api.Controllers;

public sealed record AccountCreateRequest(string MaSo, string HoTen, string Email, string? Khoa, VaiTroHeThong VaiTroHeThong, string Password);
public sealed record AccountUpdateRequest(string HoTen, string Email, string? Khoa, VaiTroHeThong VaiTroHeThong, bool DaKhoa);
public sealed record PasswordResetRequest(string Password);

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/accounts")]
public sealed class AdminAccountsController(AppDbContext db) : ControllerBase
{
    private int? Actor => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
    private static object View(NguoiDung u) => new { u.MaNguoiDung, u.MaSo, u.HoTen, u.Email, u.Khoa, VaiTroHeThong = u.VaiTroHeThong.ToString(), u.DaKhoa, u.DaXoa, u.PhaiDoiMatKhau, u.NgayTao };
    private static bool Valid(string? code, string? name, string? email) =>
        !string.IsNullOrWhiteSpace(code) && code.Length <= 30 && !string.IsNullOrWhiteSpace(name) && name.Length <= 150 &&
        !string.IsNullOrWhiteSpace(email) && email.Length <= 254 && new EmailAddressAttribute().IsValid(email);
    private static bool ValidRole(VaiTroHeThong role) => Enum.IsDefined(role);
    private async Task Log(int target, string action, string? oldValue, string? newValue, CancellationToken ct)
    {
        db.NhatKyHeThongs.Add(new NhatKyHeThong { MaNguoiDung = Actor, LoaiThucThe = "NguoiDung", MaThucThe = target,
            HanhDong = action, GiaTriCu = oldValue is null ? null : JsonSerializer.Serialize(oldValue), GiaTriMoi = newValue is null ? null : JsonSerializer.Serialize(newValue), ThoiGian = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(ct);
    }
    private static bool Conflict(DbUpdateException e) => e.InnerException is PostgresException { SqlState: "23505" };

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] string? role, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.NguoiDungs.AsNoTracking().Where(u => !u.DaXoa);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(u => u.MaSo.Contains(keyword) || u.HoTen.Contains(keyword) || u.Email.Contains(keyword));
        }
        if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<VaiTroHeThong>(role, true, out var requested)) query = query.Where(u => u.VaiTroHeThong == requested);
        var total = await query.CountAsync(ct);
        var result = await query.OrderBy(u => u.MaSo).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Ok(new { items = result.Select(View), total, page, pageSize });
    }

    [HttpPost]
    public async Task<IActionResult> Create(AccountCreateRequest body, CancellationToken ct)
    {
        if (!Valid(body.MaSo, body.HoTen, body.Email) || !ValidRole(body.VaiTroHeThong) || string.IsNullOrWhiteSpace(body.Password) || body.Password.Length < 8 || body.Password.Length > 128 || (body.Khoa?.Length ?? 0) > 150)
            return BadRequest(new { message = "Mã số, họ tên, email, vai trò hoặc mật khẩu (8–128 ký tự) không hợp lệ." });
        var account = new NguoiDung { MaSo = body.MaSo.Trim(), HoTen = body.HoTen.Trim(), Email = body.Email.Trim(), Khoa = body.Khoa?.Trim(),
            VaiTroHeThong = body.VaiTroHeThong, PasswordHash = PasswordHashHelper.HashPassword(body.Password), PhaiDoiMatKhau = true, NgayTao = DateTimeOffset.UtcNow };
        db.NguoiDungs.Add(account);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (Conflict(e)) { return Conflict(new { message = "Mã số hoặc email đã tồn tại." }); }
        await Log(account.MaNguoiDung, HanhDongNhatKy.Add, null, account.VaiTroHeThong.ToString(), ct);
        return StatusCode(201, View(account));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, AccountUpdateRequest body, CancellationToken ct)
    {
        var user = await db.NguoiDungs.FirstOrDefaultAsync(u => u.MaNguoiDung == id && !u.DaXoa, ct);
        if (user is null) return NotFound();
        if (!Valid(user.MaSo, body.HoTen, body.Email) || !ValidRole(body.VaiTroHeThong) || (body.Khoa?.Length ?? 0) > 150)
            return BadRequest(new { message = "Dữ liệu tài khoản không hợp lệ." });
        if (id == Actor && (body.DaKhoa || body.VaiTroHeThong != VaiTroHeThong.Admin))
            return Conflict(new { message = "Không thể tự khóa hoặc hạ quyền tài khoản đang đăng nhập." });
        if (user.VaiTroHeThong == VaiTroHeThong.Admin && (body.VaiTroHeThong != VaiTroHeThong.Admin || body.DaKhoa) &&
            !await db.NguoiDungs.AnyAsync(u => u.MaNguoiDung != id && !u.DaXoa && !u.DaKhoa && u.VaiTroHeThong == VaiTroHeThong.Admin, ct))
            return Conflict(new { message = "Phải còn ít nhất một Admin hoạt động." });
        if (user.VaiTroHeThong == VaiTroHeThong.SinhVien && body.VaiTroHeThong != VaiTroHeThong.SinhVien &&
            (await db.NhomSinhViens.AnyAsync(n => n.MaTruongNhom == id && !n.DaXoa, ct) ||
             await db.ThanhVienNhoms.AnyAsync(m => m.MaSinhVien == id && m.TrangThai == TrangThaiThanhVienNhom.DaVao && !m.NhomSinhVien.DaXoa, ct)))
            return Conflict(new { message = "Sinh viên đang thuộc nhóm nghiên cứu; cần xử lý trong module Nhóm trước khi đổi vai trò." });
        if (user.VaiTroHeThong == VaiTroHeThong.GiangVien && body.VaiTroHeThong != VaiTroHeThong.GiangVien &&
            (await db.VaiTroGiangViens.AnyAsync(v => v.MaGiangVien == id && v.NgayKetThuc == null, ct) ||
             await db.ThanhVienHoiDongs.AnyAsync(v => v.MaGiangVien == id, ct)))
            return Conflict(new { message = "Giảng viên còn phân công nghiệp vụ; phải xử lý ở module Khoa trước khi đổi vai trò." });
        var old = $"{user.VaiTroHeThong}; locked={user.DaKhoa}";
        var changedAccess = user.VaiTroHeThong != body.VaiTroHeThong || user.DaKhoa != body.DaKhoa;
        user.HoTen = body.HoTen.Trim(); user.Email = body.Email.Trim(); user.Khoa = body.Khoa?.Trim();
        user.VaiTroHeThong = body.VaiTroHeThong; user.DaKhoa = body.DaKhoa; user.NgayCapNhat = DateTimeOffset.UtcNow;
        if (changedAccess)
        {
            var sessions = await db.PhienDangNhaps.Where(p => p.MaNguoiDung == id && p.ThoiGianThuHoi == null).ToListAsync(ct);
            foreach (var session in sessions) session.ThoiGianThuHoi = DateTimeOffset.UtcNow;
        }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (Conflict(e)) { return Conflict(new { message = "Email đã được sử dụng." }); }
        await Log(id, HanhDongNhatKy.Update, old, $"{user.VaiTroHeThong}; locked={user.DaKhoa}", ct);
        return Ok(View(user));
    }

    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, PasswordResetRequest body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body.Password) || body.Password.Length < 8 || body.Password.Length > 128) return BadRequest(new { message = "Mật khẩu phải có 8–128 ký tự." });
        var user = await db.NguoiDungs.FirstOrDefaultAsync(u => u.MaNguoiDung == id && !u.DaXoa, ct);
        if (user is null) return NotFound();
        user.PasswordHash = PasswordHashHelper.HashPassword(body.Password);
        user.PhaiDoiMatKhau = true;
        user.NgayCapNhat = DateTimeOffset.UtcNow;
        var sessions = await db.PhienDangNhaps.Where(p => p.MaNguoiDung == id && p.ThoiGianThuHoi == null).ToListAsync(ct);
        foreach (var session in sessions) session.ThoiGianThuHoi = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await Log(id, HanhDongNhatKy.Update, null, null, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        if (id == Actor) return Conflict(new { message = "Không thể tự xóa tài khoản đang đăng nhập." });
        var user = await db.NguoiDungs.FirstOrDefaultAsync(u => u.MaNguoiDung == id && !u.DaXoa, ct);
        if (user is null) return NotFound();
        if (user.VaiTroHeThong == VaiTroHeThong.Admin && !await db.NguoiDungs.AnyAsync(u => u.MaNguoiDung != id && !u.DaXoa && !u.DaKhoa && u.VaiTroHeThong == VaiTroHeThong.Admin, ct))
            return Conflict(new { message = "Phải còn ít nhất một Admin hoạt động." });
        // Do not break historical FKs or existing research assignments.
        if (await db.VaiTroGiangViens.AnyAsync(v => v.MaGiangVien == id && v.NgayKetThuc == null, ct) ||
            await db.ThanhVienHoiDongs.AnyAsync(v => v.MaGiangVien == id, ct) ||
            await db.NhomSinhViens.AnyAsync(n => n.MaTruongNhom == id && !n.DaXoa, ct) ||
            await db.ThanhVienNhoms.AnyAsync(m => m.MaSinhVien == id && m.TrangThai == TrangThaiThanhVienNhom.DaVao && !m.NhomSinhVien.DaXoa, ct))
            return Conflict(new { message = "Tài khoản còn vai trò hoặc nhóm đang quản lý. Hãy khóa tài khoản và xử lý phân công trước." });
        user.DaXoa = true; user.DaKhoa = true; user.NgayCapNhat = DateTimeOffset.UtcNow;
        var sessions = await db.PhienDangNhaps.Where(p => p.MaNguoiDung == id && p.ThoiGianThuHoi == null).ToListAsync(ct);
        foreach (var session in sessions) session.ThoiGianThuHoi = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await Log(id, HanhDongNhatKy.Delete, null, "DaXoa", ct);
        return NoContent();
    }
}

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/business-assignments")]
public sealed class AdminBusinessAssignmentsController(AppDbContext db) : ControllerBase
{
    // Business assignments belong to Khoa/approval workflows, never bypass their locks here.
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? roundId, CancellationToken ct)
    {
        var lecturer = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => !roundId.HasValue || v.DeTai.MaDot == roundId)
            .OrderByDescending(v => v.NgayPhanCong)
            .Select(v => new { v.MaVaiTro, v.MaDeTai, v.DeTai.MaDot, v.DeTai.TenDeTai,
                v.MaGiangVien, v.GiangVien.HoTen, Role = v.LoaiVaiTro.ToString(),
                Stage = v.GiaiDoanPhanCong.ToString(), v.NgayPhanCong, v.NgayKetThuc }).Take(200).ToListAsync(ct);
        var councils = await db.ThanhVienHoiDongs.AsNoTracking()
            .Where(v => !roundId.HasValue || v.HoiDong.MaDot == roundId)
            .Select(v => new { v.MaHoiDong, v.HoiDong.MaDot, v.MaGiangVien, v.GiangVien.HoTen,
                Role = v.LoaiVaiTro.ToString(), v.HoiDong.TenHoiDong }).Take(200).ToListAsync(ct);
        return Ok(new { lecturer, councils });
    }
}
