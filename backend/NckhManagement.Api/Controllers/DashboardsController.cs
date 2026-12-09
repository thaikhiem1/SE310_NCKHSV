using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Controllers;

/// <summary>Read-only, role-scoped summaries computed from existing tables; no schema changes.</summary>
[ApiController]
[Authorize(Roles = "SinhVien,GiangVien,Khoa,Admin")]
[Route("api/dashboard")]
public sealed class DashboardsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Unauthorized();
        var role = User.FindFirstValue(ClaimTypes.Role);
        var active = await db.DotDangKys.AsNoTracking()
            .Where(d => !d.DaXoa && d.TrangThai == TrangThaiDotDangKy.DaKichHoat)
            .Select(d => new { d.MaDot, d.TenDot, d.NgayBatDau, d.NgayKetThuc }).FirstOrDefaultAsync(ct);
        var round = active?.MaDot;
        var cards = new List<object>();
        var actions = new List<object>();
        var recent = new List<object>();
        if (role == "Admin")
        {
            cards.Add(new { label = "Tài khoản đang hoạt động", value = await db.NguoiDungs.CountAsync(u => !u.DaXoa && !u.DaKhoa, ct) });
            cards.Add(new { label = "Tài khoản bị khóa", value = await db.NguoiDungs.CountAsync(u => !u.DaXoa && u.DaKhoa, ct) });
            cards.Add(new { label = "Đợt nghiên cứu", value = await db.DotDangKys.CountAsync(d => !d.DaXoa, ct) });
            cards.Add(new { label = "Nhật ký 7 ngày", value = await db.NhatKyHeThongs.CountAsync(n => n.ThoiGian >= DateTimeOffset.UtcNow.AddDays(-7), ct) });
            actions.Add(new { label = "Quản lý tài khoản", to = "/admin/accounts" });
            actions.Add(new { label = "Theo dõi nhóm", to = "/admin/groups-overview" });
            actions.Add(new { label = "Nhật ký hệ thống", to = "/admin/audit-logs" });
        }
        else if (role == "Khoa")
        {
            cards.Add(new { label = "Nhóm trong đợt hiện tại", value = round.HasValue ? await db.NhomSinhViens.CountAsync(n => n.MaDot == round && !n.DaXoa, ct) : 0 });
            cards.Add(new { label = "Đề tài chờ Khoa duyệt", value = round.HasValue ? await db.DeTais.CountAsync(d => d.MaDot == round && (d.TrangThai == "ChoKhoaDuyet" || d.TrangThai == TrangThaiDeTai.ChoKhoa) && !d.DaHuy, ct) : 0 });
            cards.Add(new { label = "Yêu cầu chờ duyệt", value = await db.YeuCaus.CountAsync(y => y.TrangThai == TrangThaiYeuCau.ChoDuyet && (!round.HasValue || y.MaDot == round), ct) });
            cards.Add(new { label = "Đề tài đã duyệt", value = round.HasValue ? await db.DeTais.CountAsync(d => d.MaDot == round && d.KhoaNhomVaGVHD && !d.DaHuy, ct) : 0 });
            // Faculty's operational queues, derived from the shared topic lifecycle.
            // These counts are read-only and restricted to the active round.
            var awaitingReviewer = round.HasValue
                ? await db.DeTais.CountAsync(d => d.MaDot == round && !d.DaHuy && d.TrangThai == TrangThaiDeTai.ChoPhanCongGVPB, ct) : 0;
            var awaitingOutlineResult = round.HasValue
                ? await db.DeTais.CountAsync(d => d.MaDot == round && !d.DaHuy && d.TrangThai == TrangThaiDeTai.ChoKhoaXacNhanDeCuong, ct) : 0;
            var awaitingExecution = round.HasValue
                ? await db.DeTais.CountAsync(d => d.MaDot == round && !d.DaHuy && d.TrangThai == TrangThaiDeTai.ChoXacNhanThucHien, ct) : 0;
            var outlineInReview = round.HasValue
                ? await db.DeTais.CountAsync(d => d.MaDot == round && !d.DaHuy &&
                    (d.TrangThai == TrangThaiDeTai.ChoGVHDKiemTra || d.TrangThai == TrangThaiDeTai.ChoPhanBien || d.TrangThai == TrangThaiDeTai.DeCuongCanSua), ct) : 0;
            cards.Add(new { label = "Chờ phân công GVPB", value = awaitingReviewer });
            cards.Add(new { label = "Chờ xác nhận đề cương", value = awaitingOutlineResult });
            cards.Add(new { label = "Chờ xác nhận thực hiện", value = awaitingExecution });
            cards.Add(new { label = "Đề cương đang xử lý", value = outlineInReview });
            actions.Add(new { label = "Duyệt đề tài", to = "/khoa/approvals/topic-approval" });
            actions.Add(new { label = "Phân công GVPB", to = "/khoa/approvals/reviewer-assignment" });
            actions.Add(new { label = "Xác nhận kết quả đề cương", to = "/khoa/approvals/outline-results" });
            actions.Add(new { label = "Xác nhận thực hiện", to = "/khoa/approvals/execution-confirmations" });
            actions.Add(new { label = "Xử lý yêu cầu ngoại lệ", to = "/khoa/approvals/registration-restrictions" });
            actions.Add(new { label = "Theo dõi nhóm", to = "/khoa/groups-overview" });
            actions.Add(new { label = "Xem cấu hình đợt", to = "/khoa/round-config/view" });
        }
        else if (role == "GiangVien")
        {
            cards.Add(new { label = "Đề tài đã đăng", value = await db.DeTais.CountAsync(d => d.MaNguoiTao == actor && d.NguonDeXuat == NguonDeXuat.GV_DeXuat && !d.DaHuy, ct) });
            var accepted = new[] { TrangThaiDeTai.ChoKhoa, TrangThaiDeTai.CanSuaDeXuat, TrangThaiDeTai.ChoNopDeCuong,
                TrangThaiDeTai.ChoGVHDKiemTra, TrangThaiDeTai.DeCuongCanSua, TrangThaiDeTai.ChoPhanCongGVPB,
                TrangThaiDeTai.ChoPhanBien, TrangThaiDeTai.ChoKhoaXacNhanDeCuong, TrangThaiDeTai.ChoXacNhanThucHien,
                TrangThaiDeTai.DangThucHien };
            cards.Add(new { label = "Đã nhận hướng dẫn", value = await db.VaiTroGiangViens.Where(v => v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null && !v.DeTai.DaHuy && accepted.Contains(v.DeTai.TrangThai)).Select(v => v.MaDeTai).Distinct().CountAsync(ct) });
            cards.Add(new { label = "Đề tài chờ GVHD", value = await db.VaiTroGiangViens.Where(v => v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null && !v.DeTai.DaHuy && v.DeTai.TrangThai == TrangThaiDeTai.ChoGVHD).Select(v => v.MaDeTai).Distinct().CountAsync(ct) });
            cards.Add(new { label = "Phân công phản biện", value = await db.VaiTroGiangViens.Where(v => v.MaGiangVien == actor && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null).Select(v => v.MaDeTai).Distinct().CountAsync(ct) });
            actions.Add(new { label = "Duyệt đề xuất", to = "/giangvien/supervisor/group-proposals" });
            actions.Add(new { label = "Kiểm tra đề cương", to = "/giangvien/supervisor/outline-check" });
            actions.Add(new { label = "Đề tài đã đăng", to = "/giangvien/supervisor/posted-topics" });
        }
        else if (role == "SinhVien")
        {
            var groupIds = db.NhomSinhViens.Where(n => !n.DaXoa && (!round.HasValue || n.MaDot == round) &&
                (n.MaTruongNhom == actor || db.ThanhVienNhoms.Any(m => m.MaNhom == n.MaNhom && m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)));
            cards.Add(new { label = "Nhóm của tôi trong đợt", value = round.HasValue ? await groupIds.CountAsync(ct) : 0 });
            cards.Add(new { label = "Lời mời đang chờ", value = await db.ThanhVienNhoms.CountAsync(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.ChoXacNhan && !m.NhomSinhVien.DaXoa && (!round.HasValue || m.MaDot == round), ct) });
            cards.Add(new { label = "Đề tài của nhóm", value = round.HasValue ? await groupIds.CountAsync(n => n.MaDeTai != null, ct) : 0 });
            cards.Add(new { label = "Thông báo chưa đọc", value = await db.ThongBaos.CountAsync(t => t.MaNguoiDung == actor && !t.DaDoc, ct) });
            actions.Add(new { label = "Nhóm của tôi", to = "/sinhvien/group-topic/my-group" });
            actions.Add(new { label = "Lời mời nhóm", to = "/sinhvien/group-topic/invitations" });
            actions.Add(new { label = "Đề tài GV đăng", to = "/sinhvien/group-topic/topics" });
        }
        else return Forbid();

        // Only include public title and status of topics scoped to a student's real membership.
        if (role == "SinhVien")
        {
            var mine = await (from g in db.NhomSinhViens.AsNoTracking()
                join d in db.DeTais.AsNoTracking() on g.MaDeTai equals d.MaDeTai
                where !g.DaXoa && (g.MaTruongNhom == actor || db.ThanhVienNhoms.Any(m => m.MaNhom == g.MaNhom && m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao))
                orderby d.NgayCapNhat descending
                select new { title = d.TenDeTai, status = d.TrangThai }).Take(5).ToListAsync(ct);
            recent.AddRange(mine);
        }
        else if (role == "GiangVien")
        {
            var mine = await db.VaiTroGiangViens.AsNoTracking().Where(v => v.MaGiangVien == actor && v.NgayKetThuc == null)
                .OrderByDescending(v => v.DeTai.NgayCapNhat)
                .Select(v => new { title = v.DeTai.TenDeTai, status = v.DeTai.TrangThai }).Take(5).ToListAsync(ct);
            recent.AddRange(mine);
        }
        else
        {
            var latest = await db.DeTais.AsNoTracking().Where(d => role != "Khoa" || (round.HasValue && d.MaDot == round.Value))
                .OrderByDescending(d => d.NgayCapNhat)
                .Select(d => new { title = d.TenDeTai, status = d.TrangThai }).Take(5).ToListAsync(ct);
            recent.AddRange(latest);
        }
        return Ok(new { role, currentRound = active, cards, actions, recent });
    }
}
