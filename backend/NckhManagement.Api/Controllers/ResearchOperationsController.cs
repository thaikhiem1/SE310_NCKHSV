using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Services.DefenseScheduling;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Controllers;

/// <summary>
/// Vùng chức năng độc lập dành cho K07/K08, K09–K11, K14, GV15 và AD07.
/// Chỉ thao tác trên bảng đã tồn tại; không quyết định đạt bảo vệ hoặc nghiệm thu
/// khi chưa có nguồn đánh giá/hồ sơ cần thiết theo đặc tả.
/// </summary>
[Route("api/research-operations")]
public sealed class ResearchOperationsController(AppDbContext db, DefenseCommitteeService committeeService,
    IDefenseSchedulingService schedulingService, ScheduleChangeService scheduleChangeService,
    ScheduleNotificationService notificationService) : GroupResearchControllerBase
{
    private const string EligibleForDefense = TrangThaiDeTai.DuDieuKienBaoVe;
    private const string ScheduleChange = "DoiLichBaoVe";

    [HttpGet("rounds")]
    [Authorize(Roles = "Khoa,Admin,GiangVien")]
    public Task<IActionResult> Rounds(CancellationToken ct) => Run(async () => Ok(await db.DotDangKys
        .AsNoTracking().Where(d => !d.DaXoa && d.TrangThai != TrangThaiDotDangKy.Nhap)
        .OrderByDescending(d => d.TrangThai == TrangThaiDotDangKy.DaKichHoat)
        .ThenByDescending(d => d.NgayBatDau)
        .Select(d => new { d.MaDot, d.TenDot, trangThai = d.TrangThai.ToString() })
        .ToListAsync(ct)));

    [HttpGet("faculty/progress")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Progress([FromQuery] int roundId, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(roundId, ct);
        var midtermEnabled = await db.CauHinhDots.AsNoTracking()
            .Where(c => c.MaDot == roundId).Select(c => c.BatBaoCaoGiuaKy).FirstOrDefaultAsync(ct);
        var items = await db.DeTais.AsNoTracking()
            .Where(d => d.MaDot == roundId && !d.DaHuy && d.KhoaNhomVaGVHD)
            .OrderByDescending(d => d.NgayCapNhat).Take(200)
            .Select(d => new
            {
                d.MaDeTai, d.TenDeTai, d.TrangThai,
                tongCongViec = db.CongViecs.Count(t => !t.DaXoa && t.GiaiDoan.MaDeTai == d.MaDeTai),
                hoanThanh = db.CongViecs.Count(t => !t.DaXoa && t.GiaiDoan.MaDeTai == d.MaDeTai && t.TrangThai == TrangThaiCongViec.HoanThanh),
                treHan = db.CongViecs.Count(t => !t.DaXoa && t.GiaiDoan.MaDeTai == d.MaDeTai &&
                    t.HanChot < DateTimeOffset.UtcNow && t.TrangThai != TrangThaiCongViec.HoanThanh),
                coBaoCaoGiuaKy = db.TaiLieus.Any(t => t.MaDeTai == d.MaDeTai &&
                    (t.LoaiTaiLieu == "BAO_CAO_GIUA_KY" || t.LoaiTaiLieu == "BaoCaoGiuaKy"))
            }).ToListAsync(ct);
        return Ok(new { roundId, midtermEnabled, limited = items.Count == 200, items });
    });

    [HttpGet("faculty/eligibility")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Eligibility([FromQuery] int roundId, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(roundId, ct);
        // Chưa có DIEMDANHGIA trong DbContext: không suy diễn “đủ điều kiện” từ tiến độ Kanban.
        var rows = await db.DeTais.AsNoTracking().Where(d => d.MaDot == roundId && !d.DaHuy && d.KhoaNhomVaGVHD)
            .OrderByDescending(d => d.NgayCapNhat).Take(200)
            .Select(d => new
            {
                d.MaDeTai, d.TenDeTai, d.TrangThai,
                coBaoCaoCuoiKy = db.TaiLieus.Any(t => t.MaDeTai == d.MaDeTai &&
                    (t.LoaiTaiLieu == "BAO_CAO_CUOI_KY" || t.LoaiTaiLieu == "BaoCaoCuoiKy")),
                soTaiLieu = db.TaiLieus.Count(t => t.MaDeTai == d.MaDeTai && t.LoaiTaiLieu != "KhongGianTaiLieu")
            }).ToListAsync(ct);
        return Ok(new
        {
            roundId,
            scoringConnected = false,
            explanation = "Chưa có dữ liệu điểm GVHD/GVPB và quy trình báo cáo cuối kỳ hoàn chỉnh để tự đánh giá đủ điều kiện bảo vệ.",
            limited = rows.Count == 200,
            items = rows.Select(d => new { d.MaDeTai, d.TenDeTai, d.TrangThai, d.coBaoCaoCuoiKy,
                d.soTaiLieu, dieuKien = d.TrangThai == EligibleForDefense ? "DaDuocXacNhan" : "ChuaDuCoSoXacMinh" })
        });
    });

    [HttpGet("faculty/acceptance")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Acceptance([FromQuery] int roundId, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(roundId, ct);
        var items = await db.DeTais.AsNoTracking().Where(d => d.MaDot == roundId && !d.DaHuy && d.KhoaNhomVaGVHD)
            .OrderByDescending(d => d.NgayCapNhat).Take(200)
            .Select(d => new
            {
                d.MaDeTai, d.TenDeTai, d.TrangThai, d.DaLuuTru, d.NgayLuuTru,
                soTaiLieu = db.TaiLieus.Count(t => t.MaDeTai == d.MaDeTai && t.LoaiTaiLieu != "KhongGianTaiLieu"),
                soLanNghiemThu = db.NghiemThus.Count(n => n.MaDeTai == d.MaDeTai),
                ketQuaGanNhat = db.NghiemThus.Where(n => n.MaDeTai == d.MaDeTai)
                    .OrderByDescending(n => n.LanNghiemThu).Select(n => (KetQuaNghiemThu?)n.KetQua).FirstOrDefault()
            }).ToListAsync(ct);
        return Ok(new { roundId, limited = items.Count == 200, dossierWorkflowReady = false,
            explanation = "Thiếu mô hình HOSOLUUTRU/CHITIETHOSOLUUTRU/SANPHAMDAURA: chưa mở thao tác xác nhận nghiệm thu.",
            items = items.Select(d => new { d.MaDeTai, d.TenDeTai, d.TrangThai, d.DaLuuTru, d.NgayLuuTru,
                d.soTaiLieu, d.soLanNghiemThu, ketQuaGanNhat = d.ketQuaGanNhat?.ToString() }) });
    });

    [HttpGet("archive")]
    [Authorize(Roles = "Khoa,Admin,GiangVien,SinhVien")]
    public Task<IActionResult> Archive([FromQuery] int? roundId, [FromQuery] string? keyword,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) => Run(async () =>
    {
        if (page < 1 || pageSize is < 1 or > 50) throw new RegistrationProblem(422, "Trang hoặc kích thước trang không hợp lệ.");
        var query = db.DeTais.AsNoTracking().Where(d => d.DaLuuTru && !d.DaHuy &&
            (d.TrangThai == "HoanTat" || d.TrangThai == "LuuTru"));
        if (roundId.HasValue) query = query.Where(d => d.MaDot == roundId.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            if (k.Length > 100) throw new RegistrationProblem(422, "Từ khóa tối đa 100 ký tự.");
            query = query.Where(d => EF.Functions.ILike(d.TenDeTai, $"%{k}%"));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(d => d.NgayLuuTru)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new { d.MaDeTai, d.MaDot, d.TenDeTai, d.TrangThai, d.NgayLuuTru,
                soTaiLieu = db.TaiLieus.Count(t => t.MaDeTai == d.MaDeTai && t.LoaiTaiLieu != "KhongGianTaiLieu") })
            .ToListAsync(ct);
        // Chỉ public metadata, không lộ đường dẫn lưu trữ, điểm hoặc tài liệu nội bộ.
        return Ok(new { items, total, page, pageSize, readonlyArchive = true });
    });

    /// <summary>Hội đồng của giảng viên hiện tại (chỉ đọc; chưa có module chấm điểm).</summary>
    [HttpGet("lecturer/committees")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> LecturerCommittees(CancellationToken ct) => Run(async () =>
    {
        var myMemberships = await db.ThanhVienHoiDongs.AsNoTracking()
            .Where(m => m.MaGiangVien == Actor)
            .OrderByDescending(m => m.HoiDong.NgayTao).Take(100)
            .Select(m => new { m.MaHoiDong, m.HoiDong.MaDot, m.HoiDong.TenHoiDong,
                m.HoiDong.TrangThai, m.LoaiVaiTro }).ToListAsync(ct);
        var ids = myMemberships.Select(m => m.MaHoiDong).ToArray();
        var members = await db.ThanhVienHoiDongs.AsNoTracking()
            .Where(m => ids.Contains(m.MaHoiDong))
            .Select(m => new { m.MaHoiDong, m.GiangVien.HoTen, m.GiangVien.MaSo,
                m.LoaiVaiTro }).ToListAsync(ct);
        var schedules = await db.LichBaoVes.AsNoTracking()
            .Where(l => ids.Contains(l.MaHoiDong)).OrderBy(l => l.ThoiGianBatDau)
            .Select(l => new { l.MaHoiDong, l.MaLich, l.MaDeTai, l.DeTai.TenDeTai,
                l.PhongBaoVe, l.ThoiGianBatDau, l.ThoiGianKetThuc,
                l.TrangThai, l.LanBaoVe, l.NgayChotDiem, l.KetLuan,
                l.NgayXacNhanChinhSua }).Take(300).ToListAsync(ct);
        return Ok(new
        {
            limited = myMemberships.Count == 100 || schedules.Count == 300,
            scoringWorkflowReady = false,
            explanation = "Chưa có nghiệp vụ nhập/chốt điểm Hội đồng hoàn chỉnh: màn hình chỉ cho phép tra cứu phân công và lịch.",
            items = myMemberships.Select(m => new
            {
                m.MaHoiDong, m.MaDot, m.TenHoiDong, m.TrangThai,
                vaiTroCuaToi = m.LoaiVaiTro.ToString(),
                thanhVien = members.Where(x => x.MaHoiDong == m.MaHoiDong)
                    .Select(x => new { x.HoTen, x.MaSo, vaiTro = x.LoaiVaiTro.ToString() }),
                lich = schedules.Where(x => x.MaHoiDong == m.MaHoiDong)
                    .Select(x => new { x.MaLich, x.MaDeTai, x.TenDeTai,
                        x.PhongBaoVe, x.ThoiGianBatDau, x.ThoiGianKetThuc,
                        trangThaiLich = x.TrangThai, x.LanBaoVe, x.NgayChotDiem,
                        ketLuan = x.KetLuan?.ToString(), x.NgayXacNhanChinhSua })
            })
        });
    });

    /// <summary>Hồ sơ đã ghi nhận của những đề tài thuộc nhóm sinh viên đăng nhập.</summary>
    [HttpGet("student/archive-outputs")]
    [Authorize(Roles = "SinhVien")]
    public Task<IActionResult> StudentArchiveOutputs(CancellationToken ct) => Run(async () =>
    {
        var groups = await db.NhomSinhViens.AsNoTracking()
            .Where(g => !g.DaXoa && g.MaDeTai != null &&
                (g.MaTruongNhom == Actor || g.ThanhVienNhoms.Any(m =>
                    m.MaSinhVien == Actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))
            .OrderByDescending(g => g.NgayTao).Take(50)
            .Select(g => new { g.MaNhom, g.MaDot, g.MaDeTai,
                tenDeTai = g.DeTai!.TenDeTai, trangThai = g.DeTai!.TrangThai,
                daLuuTru = g.DeTai!.DaLuuTru }).ToListAsync(ct);
        var topicIds = groups.Where(g => g.MaDeTai.HasValue).Select(g => g.MaDeTai!.Value).ToArray();
        var roundIds = groups.Select(g => g.MaDot).Distinct().ToArray();
        var configs = await db.CauHinhDots.AsNoTracking()
            .Where(c => roundIds.Contains(c.MaDot))
            .Select(c => new { c.MaDot, c.DanhMucHoSoBatBuoc }).ToListAsync(ct);
        var documents = await db.TaiLieus.AsNoTracking()
            .Where(t => topicIds.Contains(t.MaDeTai) && t.LoaiTaiLieu != "KhongGianTaiLieu")
            .OrderByDescending(t => t.NgayNop).Take(500)
            .Select(t => new { t.MaTaiLieu, t.MaDeTai, t.LoaiTaiLieu,
                t.PhienBan, t.TrangThai, t.NgayNop, t.KieuNguon }).ToListAsync(ct);
        return Ok(new
        {
            limited = groups.Count == 50 || documents.Count == 500,
            dossierWorkflowReady = false,
            productsWorkflowReady = false,
            explanation = "Chưa có HOSOLUUTRU/CHITIETHOSOLUUTRU/SANPHAMDAURA trong schema hiện tại. Danh sách chỉ phản ánh tài liệu đã ghi nhận; không phải hồ sơ nghiệm thu đã được xác nhận.",
            items = groups.Select(g =>
            {
                var config = configs.FirstOrDefault(c => c.MaDot == g.MaDot);
                var required = ParseRequiredDocuments(config?.DanhMucHoSoBatBuoc);
                var topicDocuments = documents.Where(d => d.MaDeTai == g.MaDeTai).ToArray();
                return new
                {
                    g.MaNhom, g.MaDot, g.MaDeTai, g.tenDeTai, g.trangThai, g.daLuuTru,
                    hasConfiguration = config != null,
                    configurationValid = required != null,
                    danhMucHoSoBatBuoc = required ?? Array.Empty<string>(),
                    taiLieu = topicDocuments.Select(d => new { d.MaTaiLieu, d.LoaiTaiLieu,
                        d.PhienBan, d.TrangThai, d.NgayNop, kieuNguon = d.KieuNguon.ToString() }),
                };
            })
        });
    });

    private static string[]? ParseRequiredDocuments(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<string>();
        try
        {
            return JsonSerializer.Deserialize<string[]>(json)?
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Select(code => code.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(50).ToArray() ?? Array.Empty<string>();
        }
        catch (JsonException) { return null; }
    }

    [HttpGet("faculty/lecturers")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Lecturers(CancellationToken ct) => Run(async () => Ok(await db.NguoiDungs.AsNoTracking()
        .Where(u => u.VaiTroHeThong == VaiTroHeThong.GiangVien && !u.DaKhoa && !u.DaXoa)
        .OrderBy(u => u.HoTen)
        .Select(u => new { u.MaNguoiDung, u.MaSo, u.HoTen }).Take(300).ToListAsync(ct)));

    [HttpGet("defense/settings")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> DefenseSettings([FromQuery] int roundId, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(roundId, ct);
        var minimum = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == roundId)
            .Select(c => (int?)c.SoTVHoiDongToiThieu).FirstOrDefaultAsync(ct);
        return Ok(new { minimumMembers = minimum ?? 3, hasConfiguration = minimum.HasValue });
    });

    [HttpGet("defense/committees")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Committees([FromQuery] int roundId, CancellationToken ct) =>
        Run(async () => Ok(await committeeService.ListAsync(roundId, ct)));

    [HttpPost("defense/committees")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> CreateCommittee([FromBody] CreateCommitteeRequest input, CancellationToken ct) =>
        Run(async () => StatusCode(201, await committeeService.CreateAsync(input, Actor, ct)));

    [HttpPut("defense/committees/{id:int}")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> UpdateCommittee(int id, [FromBody] UpdateCommitteeRequest input, CancellationToken ct) =>
        Run(async () => Ok(await committeeService.UpdateAsync(id, input, Actor, ct)));

    [HttpDelete("defense/committees/{id:int}")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> DeleteCommittee(int id, CancellationToken ct) => Run(async () =>
    {
        await committeeService.DeleteAsync(id, Actor, ct);
        return NoContent();
    });

    [HttpGet("defense/committees/{id:int}/readiness")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> CommitteeReadiness(int id, CancellationToken ct) =>
        Run(async () => Ok(await committeeService.GetReadinessAsync(id, ct)));

    [HttpGet("defense/schedules")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Schedules([FromQuery] int roundId, CancellationToken ct) =>
        Run(async () => Ok(await schedulingService.ListAsync(roundId, ct)));

    [HttpGet("defense/candidates")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> DefenseCandidates([FromQuery] int roundId, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(roundId, ct);
        return Ok(await db.DeTais.AsNoTracking().Where(d => d.MaDot == roundId && !d.DaHuy && d.TrangThai == EligibleForDefense)
            .OrderBy(d => d.TenDeTai).Select(d => new { d.MaDeTai, d.TenDeTai }).Take(100).ToListAsync(ct));
    });

    [HttpPost("defense/schedules/drafts")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> CreateDraftSchedule([FromBody] CreateDraftScheduleRequest input, CancellationToken ct) => Run(async () =>
    {
        var result = await schedulingService.CreateDraftAsync(input, Actor, ct);
        return result.HopLe ? StatusCode(201, result) : StatusCode(422, new
        {
            message = "Bản xem trước có xung đột cần xử lý.", errors = result.Errors
        });
    });

    [HttpPost("defense/schedules/auto-drafts")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> CreateAutoDraftSchedules([FromBody] AutoDraftSchedulesRequest input,
        CancellationToken ct) => Run(async () =>
        StatusCode(201, await schedulingService.CreateAutoDraftsAsync(input.MaDot, Actor, ct)));

    [HttpPut("defense/schedules/{id:int}")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> UpdateSchedule(int id, [FromBody] UpdateScheduleRequest input, CancellationToken ct) =>
        Run(async () => Ok(await schedulingService.UpdateAsync(id, input, Actor, ct)));

    [HttpDelete("defense/schedules/{id:int}")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> DeleteDraftSchedule(int id, CancellationToken ct) => Run(async () =>
    {
        await schedulingService.DeleteDraftAsync(id, Actor, ct);
        return NoContent();
    });

    [HttpPost("defense/schedules/approve")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> ApproveSchedules([FromBody] ApproveSchedulesRequest input, CancellationToken ct) =>
        Run(async () => Ok(new
        {
            message = "Đã duyệt lịch chính thức.",
            count = await schedulingService.ApproveAsync(input.MaDot, Actor, ct)
        }));

    [HttpGet("defense/notifications/failures")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> NotificationFailures([FromQuery] int roundId, CancellationToken ct) =>
        Run(async () => Ok(await notificationService.FailuresAsync(roundId, ct)));

    [HttpGet("defense/schedules/history")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> ScheduleHistory([FromQuery] int roundId,
        [FromQuery] int page = 1, CancellationToken ct = default) =>
        Run(async () => Ok(await schedulingService.HistoryAsync(roundId, page, ct)));

    [HttpGet("lecturer/schedules")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> LecturerSchedules(CancellationToken ct) => Run(async () =>
        Ok(await db.LichBaoVes.AsNoTracking()
            .Where(l => l.HoiDong.ThanhVienHoiDongs.Any(m => m.MaGiangVien == Actor) ||
                db.VaiTroGiangViens.Any(v => v.MaDeTai == l.MaDeTai && v.MaGiangVien == Actor &&
                    v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null))
            .OrderBy(l => l.ThoiGianBatDau).Take(200)
            .Select(l => new { l.MaLich, l.MaHoiDong, l.HoiDong.TenHoiDong, l.MaDeTai,
                l.DeTai.TenDeTai, l.PhongBaoVe, l.ThoiGianBatDau, l.ThoiGianKetThuc,
                trangThaiLich = l.TrangThai }).ToListAsync(ct)));

    [HttpGet("lecturer/schedule-requests")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> LecturerRequests(CancellationToken ct) => Run(async () =>
        Ok(await db.YeuCaus.AsNoTracking().Where(y => y.MaNguoiGui == Actor && y.LoaiYeuCau == ScheduleChange)
            .OrderByDescending(y => y.NgayGui).Take(100)
            .Select(y => new { y.MaYeuCau, y.MaLichBaoVe, y.LyDo, trangThai = y.TrangThai.ToString(),
                y.NgayGui, y.NoiDungDeXuat, y.GhiChuDuyet }).ToListAsync(ct)));

    [HttpPost("lecturer/schedule-requests")]
    [Authorize(Roles = "GiangVien")]
    public Task<IActionResult> RequestScheduleChange([FromBody] RequestScheduleChangeRequest input,
        CancellationToken ct) => Run(async () => StatusCode(201, new
        {
            MaYeuCau = await scheduleChangeService.CreateAsync(input, Actor, ct),
            message = "Đã gửi yêu cầu đến Khoa."
        }));

    [HttpGet("defense/schedule-requests")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> FacultyScheduleRequests([FromQuery] int roundId, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(roundId, ct);
        return Ok(await db.YeuCaus.AsNoTracking().Where(y => y.LoaiYeuCau == ScheduleChange && y.MaDot == roundId)
            .OrderByDescending(y => y.NgayGui).Take(100)
            .Select(y => new { y.MaYeuCau, y.MaLichBaoVe, y.LyDo, y.NguoiGui.HoTen,
                trangThai = y.TrangThai.ToString(), y.NgayGui, y.NoiDungDeXuat, y.GhiChuDuyet }).ToListAsync(ct));
    });

    [HttpPost("defense/schedule-requests/{id:int}/decide")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> DecideScheduleChange(int id, [FromBody] DecideScheduleChangeRequest input, CancellationToken ct) =>
        Run(async () => Ok(await scheduleChangeService.DecideAsync(id, input, Actor, ct)));


    private async Task EnsureRoundAsync(int id, CancellationToken ct)
    {
        if (id <= 0 || !await db.DotDangKys.AnyAsync(d => d.MaDot == id && !d.DaXoa, ct))
            throw new RegistrationProblem(404, "Không tìm thấy đợt đăng ký.");
    }

}
