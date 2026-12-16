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
using NckhManagement.Api.Services.Completion;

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
    [Authorize(Roles = "Khoa,Admin,GiangVien,SinhVien")]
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
        return Ok(new { roundId, limited = items.Count == 200, dossierWorkflowReady = true,
            explanation = "Chi tiết và thao tác hồ sơ qua API completion.",
            items = items.Select(d => new { d.MaDeTai, d.TenDeTai, d.TrangThai, d.DaLuuTru, d.NgayLuuTru,
                d.soTaiLieu, d.soLanNghiemThu, ketQuaGanNhat = d.ketQuaGanNhat?.ToString() }) });
    });

    [HttpGet("archive")]
    [Authorize(Roles = "Khoa,Admin,GiangVien,SinhVien")]
    public Task<IActionResult> Archive([FromQuery] int? roundId, [FromQuery] string? keyword,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? field = null, CancellationToken ct = default) => Run(async () =>
    {
        if (page < 1 || page > int.MaxValue / 50 || pageSize is < 1 or > 50) throw new RegistrationProblem(422, "Trang hoặc kích thước trang không hợp lệ.");
        var query = CompletionPolicy.ArchiveTopics(db.DeTais.AsNoTracking());
        if (roundId.HasValue) query = query.Where(d => d.MaDot == roundId.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            if (k.Length > 100) throw new RegistrationProblem(422, "Từ khóa tối đa 100 ký tự.");
            query = query.Where(d => EF.Functions.ILike(d.TenDeTai, $"%{k}%") || db.ChiMucLuuTrus.Any(x => x.MaDeTai == d.MaDeTai && (EF.Functions.ILike(x.TuKhoa, $"%{k}%") || EF.Functions.ILike(x.LinhVuc, $"%{k}%"))));
        }
        if (!string.IsNullOrWhiteSpace(field))
        {
            var value = field.Trim(); if (value.Length > 150) throw new RegistrationProblem(422, "Lĩnh vực tối đa 150 ký tự.");
            query = query.Where(d => db.ChiMucLuuTrus.Any(x => x.MaDeTai == d.MaDeTai && EF.Functions.ILike(x.LinhVuc, $"%{value}%")));
        }
        var total = await query.CountAsync(ct);
        var actor = Actor; var role = Role;
        var visibleIds = CompletionPolicy.VisibleTopics(db, db.DeTais.AsNoTracking(), actor, role).Select(t => t.MaDeTai);
        var items = await query.OrderByDescending(d => d.NgayLuuTru).ThenByDescending(d => d.MaDeTai)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new { d.MaDeTai, d.MaDot, d.TenDeTai, d.TrangThai, d.NgayLuuTru, tenDot = d.DotDangKy.TenDot,
                linhVuc = db.ChiMucLuuTrus.Where(x => x.MaDeTai == d.MaDeTai).Select(x => x.LinhVuc).FirstOrDefault(),
                tuKhoa = db.ChiMucLuuTrus.Where(x => x.MaDeTai == d.MaDeTai).Select(x => x.TuKhoa).FirstOrDefault(),
                canViewDetail = role != VaiTroHeThong.SinhVien && visibleIds.Contains(d.MaDeTai),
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
        var topicIds = groups.Where(g => g.MaDeTai.HasValue && g.trangThai != TrangThaiDeTai.KhongDatNghiemThu).Select(g => g.MaDeTai!.Value).ToArray();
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
            dossierWorkflowReady = true,
            productsWorkflowReady = true,
            explanation = "Chi tiết và thao tác hồ sơ qua API completion.",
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

    /// <summary>Lịch bảo vệ đã công bố của các đề tài thuộc nhóm sinh viên hiện tại.</summary>
    [HttpGet("student/defense-schedules")]
    [Authorize(Roles = "SinhVien")]
    public Task<IActionResult> StudentDefenseSchedules(CancellationToken ct) => Run(async () =>
    {
        var topicIds = db.NhomSinhViens.AsNoTracking()
            .Where(g => !g.DaXoa && g.MaDeTai.HasValue &&
                (g.MaTruongNhom == Actor || g.ThanhVienNhoms.Any(m =>
                    m.MaSinhVien == Actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao)))
            .Select(g => g.MaDeTai!.Value);
        var schedules = await db.LichBaoVes.AsNoTracking()
            .Where(l => topicIds.Contains(l.MaDeTai) && l.TrangThai == "ChinhThuc")
            .OrderBy(l => l.ThoiGianBatDau)
            .Select(l => new
            {
                l.MaLich, l.MaHoiDong, l.HoiDong.TenHoiDong, l.MaDeTai, l.DeTai.TenDeTai,
                l.PhongBaoVe, l.ThoiGianBatDau, l.ThoiGianKetThuc, l.LanBaoVe
            }).ToListAsync(ct);
        var committeeIds = schedules.Select(s => s.MaHoiDong).Distinct().ToArray();
        var members = await db.ThanhVienHoiDongs.AsNoTracking()
            .Where(m => committeeIds.Contains(m.MaHoiDong))
            .OrderBy(m => m.LoaiVaiTro)
            .Select(m => new
            {
                m.MaHoiDong, m.GiangVien.HoTen, m.GiangVien.MaSo,
                vaiTro = m.LoaiVaiTro.ToString()
            }).ToListAsync(ct);
        return Ok(schedules.Select(s => new
        {
            s.MaLich, s.MaHoiDong, s.TenHoiDong, s.MaDeTai, s.TenDeTai,
            s.PhongBaoVe, s.ThoiGianBatDau, s.ThoiGianKetThuc, s.LanBaoVe,
            thanhVien = members.Where(m => m.MaHoiDong == s.MaHoiDong)
                .Select(m => new { m.HoTen, m.MaSo, m.vaiTro })
        }));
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
        Run(async () =>
        {
            var result = await schedulingService.ApproveAsync(input.MaDot, Actor, ct);
            return Ok(new
            {
                message = result.Skipped.Count == 0
                    ? "Đã duyệt lịch chính thức."
                    : $"Đã duyệt {result.Approved} lịch chính thức, bỏ qua {result.Skipped.Count} lịch của đề tài không còn đủ điều kiện.",
                count = result.Approved,
                skipped = result.Skipped
            });
        });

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
