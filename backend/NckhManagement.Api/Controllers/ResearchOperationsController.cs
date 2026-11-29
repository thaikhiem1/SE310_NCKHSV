using System.Data;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Registrations;
using NckhManagement.Api.Services.Completion;

namespace NckhManagement.Api.Controllers;

/// <summary>
/// Vùng chức năng độc lập dành cho K07/K08, K09–K11, K14, GV15 và AD07.
/// Chỉ thao tác trên bảng đã tồn tại; không quyết định đạt bảo vệ hoặc nghiệm thu
/// khi chưa có nguồn đánh giá/hồ sơ cần thiết theo đặc tả.
/// </summary>
[Route("api/research-operations")]
public sealed class ResearchOperationsController(AppDbContext db) : GroupResearchControllerBase
{
    private const string EligibleForDefense = "DuDieuKienBaoVe";
    private const string ScheduleChange = "DoiLichBaoVe";
    private const string ScheduledDraft = "DuKien";
    private const string ScheduledOfficial = "ChinhThuc";

    public sealed record CommitteeMemberInput(int MaGiangVien, string LoaiVaiTro);
    public sealed record CreateCommitteeInput(int MaDot, string TenHoiDong, List<CommitteeMemberInput> ThanhVien);
    public sealed record DraftScheduleInput(int MaHoiDong, int MaDeTai, string PhongBaoVe,
        DateTimeOffset ThoiGianBatDau, DateTimeOffset ThoiGianKetThuc);
    public sealed record ScheduleChangeInput(int MaLich, string LyDo, string PhongBaoVe,
        DateTimeOffset ThoiGianBatDau, DateTimeOffset ThoiGianKetThuc);
    public sealed record DecideScheduleChangeInput(bool ChapNhan, string? GhiChu);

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
        var privileged = role is VaiTroHeThong.Khoa or VaiTroHeThong.Admin;
        var lecturer = role == VaiTroHeThong.GiangVien;
        var items = await query.OrderByDescending(d => d.NgayLuuTru).ThenByDescending(d => d.MaDeTai)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(d => new { d.MaDeTai, d.MaDot, d.TenDeTai, d.TrangThai, d.NgayLuuTru, tenDot = d.DotDangKy.TenDot,
                linhVuc = db.ChiMucLuuTrus.Where(x => x.MaDeTai == d.MaDeTai).Select(x => x.LinhVuc).FirstOrDefault(),
                tuKhoa = db.ChiMucLuuTrus.Where(x => x.MaDeTai == d.MaDeTai).Select(x => x.TuKhoa).FirstOrDefault(),
                canViewDetail = privileged || (lecturer && (d.VaiTroGiangViens.Any(v => v.MaGiangVien == actor) || d.LichBaoVes.Any(l => db.ThanhVienHoiDongs.Any(m => m.MaHoiDong == l.MaHoiDong && m.MaGiangVien == actor)))) ||
                    (role == VaiTroHeThong.SinhVien && db.NhomSinhViens.Any(g => g.MaDeTai == d.MaDeTai && !g.DaXoa && g.ThanhVienNhoms.Any(m => m.MaSinhVien == actor && m.TrangThai == TrangThaiThanhVienNhom.DaVao))),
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
    public Task<IActionResult> Committees([FromQuery] int roundId, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(roundId, ct);
        var councils = await db.HoiDongs.AsNoTracking().Where(h => h.MaDot == roundId)
            .OrderByDescending(h => h.NgayTao).Take(100)
            .Select(h => new { h.MaHoiDong, h.MaDot, h.TenHoiDong, h.TrangThai, h.NgayTao }).ToListAsync(ct);
        var ids = councils.Select(c => c.MaHoiDong).ToArray();
        var members = await db.ThanhVienHoiDongs.AsNoTracking().Where(m => ids.Contains(m.MaHoiDong))
            .Select(m => new { m.MaHoiDong, m.MaGiangVien, m.GiangVien.HoTen,
                m.GiangVien.MaSo, m.LoaiVaiTro }).ToListAsync(ct);
        return Ok(councils.Select(c => new { c.MaHoiDong, c.MaDot, c.TenHoiDong, c.TrangThai, c.NgayTao,
            thanhVien = members.Where(m => m.MaHoiDong == c.MaHoiDong)
                .Select(m => new { m.MaHoiDong, m.MaGiangVien, m.HoTen, m.MaSo, vaiTro = m.LoaiVaiTro.ToString() }) }));
    });

    [HttpPost("defense/committees")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> CreateCommittee([FromBody] CreateCommitteeInput input, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(input.MaDot, ct);
        var name = input.TenHoiDong?.Trim() ?? "";
        if (name.Length is < 3 or > 150) throw new RegistrationProblem(422, "Tên Hội đồng phải từ 3–150 ký tự.");
        var members = input.ThanhVien ?? [];
        var minCount = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == input.MaDot)
            .Select(c => (int?)c.SoTVHoiDongToiThieu).SingleOrDefaultAsync(ct);
        if (!minCount.HasValue) throw new RegistrationProblem(409, "Đợt chưa có cấu hình số thành viên Hội đồng.");
        if (members.Count < Math.Max(3, minCount.Value) || members.Select(m => m.MaGiangVien).Distinct().Count() != members.Count ||
            members.Count(m => m.LoaiVaiTro == "ChuTich") != 1 || members.Count(m => m.LoaiVaiTro == "ThuKy") != 1 ||
            members.Any(m => m.LoaiVaiTro is not ("ChuTich" or "ThuKy" or "UyVien")))
            throw new RegistrationProblem(422, "Hội đồng cần một Chủ tịch, một Thư ký, đủ thành viên tối thiểu và không trùng giảng viên.");
        var memberIds = members.Select(m => m.MaGiangVien).ToArray();
        var valid = await db.NguoiDungs.CountAsync(u => memberIds.Contains(u.MaNguoiDung) &&
            u.VaiTroHeThong == VaiTroHeThong.GiangVien && !u.DaKhoa && !u.DaXoa, ct);
        if (valid != memberIds.Length) throw new RegistrationProblem(422, "Danh sách có người dùng không phải Giảng viên đang hoạt động.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var council = new HoiDong { MaDot = input.MaDot, TenHoiDong = name, TrangThai = "Nhap", MaNguoiTao = Actor,
            NgayTao = DateTimeOffset.UtcNow };
        db.HoiDongs.Add(council);
        foreach (var member in members)
            db.ThanhVienHoiDongs.Add(new ThanhVienHoiDong { HoiDong = council, MaGiangVien = member.MaGiangVien,
                LoaiVaiTro = Enum.Parse<LoaiVaiTroHoiDong>(member.LoaiVaiTro) });
        await db.SaveChangesAsync(ct);
        Log("ADD", "HoiDong", council.MaHoiDong, null, new { council.MaDot, council.TenHoiDong,
            members = members.Select(m => new { m.MaGiangVien, m.LoaiVaiTro }) }, null);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return StatusCode(201, new { council.MaHoiDong, message = "Đã tạo Hội đồng ở trạng thái nháp." });
    });

    [HttpGet("defense/schedules")]
    [Authorize(Roles = "Khoa")]
    public Task<IActionResult> Schedules([FromQuery] int roundId, CancellationToken ct) => Run(async () =>
    {
        await EnsureRoundAsync(roundId, ct);
        return Ok(await db.LichBaoVes.AsNoTracking().Where(l => l.HoiDong.MaDot == roundId)
            .OrderBy(l => l.ThoiGianBatDau).Take(200)
            .Select(l => new { l.MaLich, l.MaHoiDong, l.HoiDong.TenHoiDong, l.MaDeTai,
                l.DeTai.TenDeTai, l.DeTai.TrangThai, l.PhongBaoVe, l.ThoiGianBatDau,
                l.ThoiGianKetThuc, l.LanBaoVe, TrangThaiLich = l.TrangThai }).ToListAsync(ct));
    });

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
    public Task<IActionResult> CreateDraftSchedule([FromBody] DraftScheduleInput input, CancellationToken ct) => Run(async () =>
    {
        ValidateSlot(input.ThoiGianBatDau, input.ThoiGianKetThuc, input.PhongBaoVe);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var council = await db.HoiDongs.SingleOrDefaultAsync(h => h.MaHoiDong == input.MaHoiDong, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy Hội đồng.");
        var topic = await db.DeTais.SingleOrDefaultAsync(d => d.MaDeTai == input.MaDeTai && d.MaDot == council.MaDot, ct)
            ?? throw new RegistrationProblem(422, "Đề tài không thuộc cùng đợt với Hội đồng.");
        if (topic.DaHuy || topic.TrangThai != EligibleForDefense)
            throw new RegistrationProblem(409, "Đề tài chưa được xác nhận đủ điều kiện bảo vệ; không thể xếp lịch.");
        await CheckCouncilAsync(council.MaHoiDong, topic.MaDeTai, council.MaDot, ct);
        if (await db.LichBaoVes.AnyAsync(l => l.MaDeTai == topic.MaDeTai && l.TrangThai != "DaHuy", ct))
            throw new RegistrationProblem(409, "Đề tài đã có lịch bảo vệ; không thể tạo thêm lịch cho cùng lượt bảo vệ.");
        await CheckConflictAsync(input.MaHoiDong, topic.MaDeTai, input.PhongBaoVe.Trim(),
            input.ThoiGianBatDau, input.ThoiGianKetThuc, null, ct);
        var attempt = await db.LichBaoVes.Where(l => l.MaDeTai == input.MaDeTai)
            .Select(l => (int?)l.LanBaoVe).MaxAsync(ct) ?? 0;
        var draft = new LichBaoVe { MaHoiDong = council.MaHoiDong, MaDeTai = topic.MaDeTai,
            LanBaoVe = attempt + 1, PhongBaoVe = input.PhongBaoVe.Trim(),
            ThoiGianBatDau = input.ThoiGianBatDau.ToUniversalTime(),
            ThoiGianKetThuc = input.ThoiGianKetThuc.ToUniversalTime(), TrangThai = ScheduledDraft };
        db.LichBaoVes.Add(draft);
        await db.SaveChangesAsync(ct);
        Log("ADD", "LichBaoVe", draft.MaLich, topic.MaDeTai,
            new { draft.MaHoiDong, draft.MaDeTai, draft.PhongBaoVe, draft.ThoiGianBatDau, draft.ThoiGianKetThuc },
            "Lịch dự kiến; chưa được công bố chính thức.");
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return StatusCode(201, new { draft.MaLich, message = "Đã lập lịch dự kiến. Chưa phát hành lịch chính thức." });
    });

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
    public Task<IActionResult> RequestScheduleChange([FromBody] ScheduleChangeInput input, CancellationToken ct) => Run(async () =>
    {
        ValidateSlot(input.ThoiGianBatDau, input.ThoiGianKetThuc, input.PhongBaoVe);
        if (string.IsNullOrWhiteSpace(input.LyDo) || input.LyDo.Trim().Length < 10 || input.LyDo.Length > 2000)
            throw new RegistrationProblem(422, "Vui lòng nhập lý do đổi lịch từ 10–2000 ký tự.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var schedule = await db.LichBaoVes.AsNoTracking().Where(l => l.MaLich == input.MaLich)
            .Select(l => new { l.MaLich, l.MaDeTai, l.HoiDong.MaDot, l.TrangThai,
                isMember = l.HoiDong.ThanhVienHoiDongs.Any(m => m.MaGiangVien == Actor),
                isSupervisor = db.VaiTroGiangViens.Any(v => v.MaDeTai == l.MaDeTai && v.MaGiangVien == Actor &&
                    v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null) })
            .SingleOrDefaultAsync(ct) ?? throw new RegistrationProblem(404, "Không tìm thấy lịch bảo vệ.");
        if (!schedule.isMember && !schedule.isSupervisor) throw new RegistrationProblem(403, "Bạn không tham gia lịch này.");
        if (schedule.TrangThai != ScheduledOfficial)
            throw new RegistrationProblem(409, "Chỉ gửi yêu cầu đổi lịch đã công bố chính thức.");
        if (await db.YeuCaus.AnyAsync(y => y.MaLichBaoVe == input.MaLich && y.LoaiYeuCau == ScheduleChange &&
                y.TrangThai == TrangThaiYeuCau.ChoDuyet, ct))
            throw new RegistrationProblem(409, "Lịch này đã có yêu cầu đổi đang chờ Khoa xử lý.");
        var request = new YeuCau { LoaiYeuCau = ScheduleChange, MaDot = schedule.MaDot,
            MaDeTai = schedule.MaDeTai, MaLichBaoVe = schedule.MaLich, MaNguoiGui = Actor,
            LyDo = input.LyDo.Trim(), TrangThai = TrangThaiYeuCau.ChoDuyet,
            NoiDungDeXuat = JsonSerializer.Serialize(new { phongBaoVe = input.PhongBaoVe.Trim(),
                thoiGianBatDau = input.ThoiGianBatDau.ToUniversalTime(),
                thoiGianKetThuc = input.ThoiGianKetThuc.ToUniversalTime() }),
            NgayGui = DateTimeOffset.UtcNow };
        db.YeuCaus.Add(request);
        await db.SaveChangesAsync(ct);
        Log("ADD", "YeuCau", request.MaYeuCau, schedule.MaDeTai,
            new { request.LoaiYeuCau, request.MaLichBaoVe, request.NoiDungDeXuat }, input.LyDo.Trim());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return StatusCode(201, new { request.MaYeuCau, message = "Đã gửi yêu cầu đến Khoa." });
    });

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
    public Task<IActionResult> DecideScheduleChange(int id, [FromBody] DecideScheduleChangeInput input, CancellationToken ct) => Run(async () =>
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var request = await db.YeuCaus.SingleOrDefaultAsync(y => y.MaYeuCau == id && y.LoaiYeuCau == ScheduleChange, ct)
            ?? throw new RegistrationProblem(404, "Không tìm thấy yêu cầu đổi lịch.");
        if (request.TrangThai != TrangThaiYeuCau.ChoDuyet)
            throw new RegistrationProblem(409, "Yêu cầu đã được xử lý.");
        if (!input.ChapNhan && string.IsNullOrWhiteSpace(input.GhiChu))
            throw new RegistrationProblem(422, "Cần nhập lý do khi từ chối.");
        if (input.GhiChu?.Length > 2000) throw new RegistrationProblem(422, "Ghi chú tối đa 2000 ký tự.");
        var schedule = await db.LichBaoVes.SingleOrDefaultAsync(l => l.MaLich == request.MaLichBaoVe, ct)
            ?? throw new RegistrationProblem(404, "Lịch bảo vệ không còn tồn tại.");
        if (schedule.TrangThai != ScheduledOfficial)
            throw new RegistrationProblem(409, "Lịch không còn ở trạng thái chính thức.");
        var before = new { schedule.PhongBaoVe, schedule.ThoiGianBatDau, schedule.ThoiGianKetThuc };
        if (input.ChapNhan)
        {
            ScheduleChangeProposal? proposal;
            try { proposal = JsonSerializer.Deserialize<ScheduleChangeProposal>(request.NoiDungDeXuat ?? "", JsonOptions); }
            catch (JsonException) { throw new RegistrationProblem(422, "Dữ liệu đề xuất đổi lịch không hợp lệ."); }
            if (proposal is null) throw new RegistrationProblem(422, "Dữ liệu đề xuất đổi lịch trống.");
            ValidateSlot(proposal.ThoiGianBatDau, proposal.ThoiGianKetThuc, proposal.PhongBaoVe);
            await CheckCouncilAsync(schedule.MaHoiDong, schedule.MaDeTai, request.MaDot ?? 0, ct);
            await CheckConflictAsync(schedule.MaHoiDong, schedule.MaDeTai, proposal.PhongBaoVe.Trim(),
                proposal.ThoiGianBatDau, proposal.ThoiGianKetThuc, schedule.MaLich, ct);
            schedule.PhongBaoVe = proposal.PhongBaoVe.Trim();
            schedule.ThoiGianBatDau = proposal.ThoiGianBatDau.ToUniversalTime();
            schedule.ThoiGianKetThuc = proposal.ThoiGianKetThuc.ToUniversalTime();
        }
        request.TrangThai = input.ChapNhan ? TrangThaiYeuCau.DaDuyet : TrangThaiYeuCau.TuChoi;
        request.MaNguoiDuyet = Actor;
        request.NgayDuyet = DateTimeOffset.UtcNow;
        request.GhiChuDuyet = string.IsNullOrWhiteSpace(input.GhiChu) ? null : input.GhiChu.Trim();
        Log(input.ChapNhan ? "APPROVE" : "REJECT", "YeuCau", request.MaYeuCau,
            schedule.MaDeTai, input.ChapNhan ? new { schedule.PhongBaoVe, schedule.ThoiGianBatDau, schedule.ThoiGianKetThuc } : null,
            request.GhiChuDuyet ?? request.LyDo, before);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        // Chưa có module gửi lịch chính thức theo nghiệp vụ: không báo là đã gửi notification.
        return Ok(new { message = input.ChapNhan ? "Đã duyệt và cập nhật lịch. Chưa tự động gửi thông báo." : "Đã từ chối yêu cầu." });
    });

    public sealed record ScheduleChangeProposal(string PhongBaoVe, DateTimeOffset ThoiGianBatDau, DateTimeOffset ThoiGianKetThuc);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private async Task EnsureRoundAsync(int id, CancellationToken ct)
    {
        if (id <= 0 || !await db.DotDangKys.AnyAsync(d => d.MaDot == id && !d.DaXoa, ct))
            throw new RegistrationProblem(404, "Không tìm thấy đợt đăng ký.");
    }

    private static void ValidateSlot(DateTimeOffset start, DateTimeOffset end, string? room)
    {
        if (string.IsNullOrWhiteSpace(room) || room.Trim().Length > 50)
            throw new RegistrationProblem(422, "Cần nhập phòng bảo vệ tối đa 50 ký tự.");
        if (start == default || end == default || end <= start)
            throw new RegistrationProblem(422, "Khung giờ phải có bắt đầu trước kết thúc.");
    }

    private async Task CheckCouncilAsync(int councilId, int topicId, int roundId, CancellationToken ct)
    {
        var council = await db.HoiDongs.AsNoTracking().Where(h => h.MaHoiDong == councilId)
            .Select(h => new { h.MaDot, h.MaHoiDong }).SingleOrDefaultAsync(ct);
        if (council is null || council.MaDot != roundId)
            throw new RegistrationProblem(422, "Hội đồng không thuộc đợt của đề tài.");
        var minimum = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == roundId)
            .Select(c => (int?)c.SoTVHoiDongToiThieu).SingleOrDefaultAsync(ct);
        if (!minimum.HasValue) throw new RegistrationProblem(409, "Đợt chưa có cấu hình Hội đồng.");
        var members = await db.ThanhVienHoiDongs.AsNoTracking().Where(m => m.MaHoiDong == councilId)
            .Select(m => new { m.MaGiangVien, m.LoaiVaiTro }).ToListAsync(ct);
        if (members.Count < Math.Max(3, minimum.Value) ||
            members.Count(m => m.LoaiVaiTro == LoaiVaiTroHoiDong.ChuTich) != 1 ||
            members.Count(m => m.LoaiVaiTro == LoaiVaiTroHoiDong.ThuKy) != 1)
            throw new RegistrationProblem(409, "Hội đồng chưa đủ thành viên, Chủ tịch hoặc Thư ký.");
        var membersIds = members.Select(m => m.MaGiangVien).ToArray();
        if (await db.VaiTroGiangViens.AnyAsync(v => v.MaDeTai == topicId && v.NgayKetThuc == null &&
                v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && membersIds.Contains(v.MaGiangVien), ct))
            throw new RegistrationProblem(409, "GVHD của đề tài không được tham gia Hội đồng chấm chính đề tài đó.");
    }

    private async Task CheckConflictAsync(int councilId, int topicId, string room, DateTimeOffset start,
        DateTimeOffset end, int? excludeScheduleId, CancellationToken ct)
    {
        var conflicts = db.LichBaoVes.AsNoTracking().Where(l => l.TrangThai != "DaHuy" &&
            l.ThoiGianBatDau < end && start < l.ThoiGianKetThuc &&
            (!excludeScheduleId.HasValue || l.MaLich != excludeScheduleId.Value));
        if (await conflicts.AnyAsync(l => l.PhongBaoVe.ToLower() == room.ToLower(), ct))
            throw new RegistrationProblem(409, "Phòng bảo vệ đã có lịch trùng khung giờ.");
        var members = await db.ThanhVienHoiDongs.Where(m => m.MaHoiDong == councilId)
            .Select(m => m.MaGiangVien).ToListAsync(ct);
        var supervisors = await db.VaiTroGiangViens.Where(v => v.MaDeTai == topicId && v.NgayKetThuc == null &&
            v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD).Select(v => v.MaGiangVien).ToListAsync(ct);
        var involved = members.Concat(supervisors).Distinct().ToArray();
        if (await conflicts.AnyAsync(l => l.MaHoiDong == councilId ||
                l.HoiDong.ThanhVienHoiDongs.Any(m => involved.Contains(m.MaGiangVien)) ||
                db.VaiTroGiangViens.Any(v => v.MaDeTai == l.MaDeTai && v.NgayKetThuc == null &&
                    v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && involved.Contains(v.MaGiangVien)), ct))
            throw new RegistrationProblem(409, "Giảng viên hoặc Hội đồng đã có lịch trùng giờ.");
    }

    private void Log(string action, string entity, long entityId, int? topicId, object? after, string? reason,
        object? before = null)
    {
        db.NhatKyHeThongs.Add(new NhatKyHeThong { MaNguoiDung = Actor, MaDeTai = topicId,
            HanhDong = action, LoaiThucThe = entity, MaThucThe = entityId,
            GiaTriCu = before is null ? null : JsonSerializer.Serialize(before),
            GiaTriMoi = after is null ? null : JsonSerializer.Serialize(after),
            LyDo = reason, ThoiGian = DateTimeOffset.UtcNow });
    }
}
