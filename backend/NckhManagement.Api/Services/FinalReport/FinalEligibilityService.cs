using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Outlines;
using static NckhManagement.Api.Services.FinalReport.FinalReportSupport;

namespace NckhManagement.Api.Services.FinalReport;

/// <summary>
/// Xét điều kiện bảo vệ cho Khoa (UC-30): theo dõi nộp báo cáo, duyệt, chấm điểm; gia hạn riêng từng đề tài khi quá hạn
/// (có ghi hạn mới); hoặc xác định không đủ điều kiện bảo vệ (kết thúc, lưu trữ kèm nhãn, không cấm đăng ký).
/// </summary>
public sealed class FinalEligibilityService(
    AppDbContext db, IMilestoneProvider milestones, FinalReportService reports, TimeProvider clock)
{
    private static readonly string[] ListedStatuses =
    [
        TrangThaiDeTai.DangThucHien, TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy, TrangThaiDeTai.ChoChamBaoCaoCuoiKy,
        TrangThaiDeTai.DuDieuKienBaoVe, TrangThaiDeTai.KhongDuDieuKienBaoVe
    ];

    public async Task<EligibilityPage> ListAsync(int roundId, VaiTroHeThong role, CancellationToken ct)
    {
        if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) throw Problem(403, "Chỉ Khoa theo dõi điều kiện bảo vệ.");
        if (!await db.DotDangKys.AsNoTracking().AnyAsync(d => d.MaDot == roundId && !d.DaXoa, ct)) throw Problem(404, "Không tìm thấy đợt.");
        var maxResubmit = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == roundId).Select(c => c.SoLanNopLaiBaoCao).FirstOrDefaultAsync(ct);
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => t.MaDot == roundId && !t.DaHuy && t.KhoaNhomVaGVHD && ListedStatuses.Contains(t.TrangThai))
            .OrderBy(t => t.TenDeTai).Take(300)
            .Select(t => new
            {
                t.MaDeTai, t.TenDeTai, t.TrangThai,
                Leader = db.NhomSinhViens.Where(g => g.MaDeTai == t.MaDeTai && !g.DaXoa)
                    .Select(g => g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")").FirstOrDefault()
            }).ToListAsync(ct);
        if (topics.Count == 0) return new EligibilityPage(roundId, new EligibilitySummary(0, 0, 0, 0, 0, 0, 0), []);

        var ids = topics.Select(t => t.MaDeTai).ToList();
        var status = await reports.ReportStatusesAsync(ids, ct);
        var counts = await reports.SubmissionCountsAsync(ids, ct);
        var latestLate = (await db.TaiLieus.AsNoTracking()
                .Where(d => ids.Contains(d.MaDeTai) && d.LoaiTaiLieu == FinalReportPolicy.ReportType)
                .Select(d => new { d.MaDeTai, d.PhienBan, d.QuaHan }).ToListAsync(ct))
            .GroupBy(d => d.MaDeTai).ToDictionary(g => g.Key, g => g.OrderByDescending(d => d.PhienBan).First().QuaHan);
        var roles = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => ids.Contains(v.MaDeTai) && v.NgayKetThuc == null)
            .Select(v => new { v.MaDeTai, v.LoaiVaiTro, Name = v.GiangVien.HoTen + " (" + v.GiangVien.MaSo + ")" }).ToListAsync(ct);
        var scores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => ids.Contains(d.MaDeTai) && (d.LoaiDiem == FinalReportPolicy.ScoreSupervisor || d.LoaiDiem == FinalReportPolicy.ScoreReviewer))
            .Select(d => new { d.MaDeTai, d.LoaiDiem, d.DiemSo, d.ThoiGianChot }).ToListAsync(ct);
        var book = await FinalDeadlines.LoadAsync(db, [roundId], ids, ct);
        var now = clock.GetUtcNow();
        var showScores = role == VaiTroHeThong.Khoa;

        var items = topics.Select(t =>
        {
            var reportStatus = status.GetValueOrDefault(t.MaDeTai, FinalReportPolicy.NotSubmitted);
            var sup = scores.FirstOrDefault(s => s.MaDeTai == t.MaDeTai && s.LoaiDiem == FinalReportPolicy.ScoreSupervisor);
            var rev = scores.FirstOrDefault(s => s.MaDeTai == t.MaDeTai && s.LoaiDiem == FinalReportPolicy.ScoreReviewer);
            var dueSubmit = book.Effective(t.MaDeTai, roundId, MilestoneCodes.FinalReport);
            var dueSup = book.Effective(t.MaDeTai, roundId, MilestoneCodes.GradeSupervisor);
            var dueRev = book.Effective(t.MaDeTai, roundId, MilestoneCodes.GradeReviewer);
            var overdueSubmit = t.TrangThai == TrangThaiDeTai.DangThucHien && dueSubmit is { } d1 && now > d1;
            var overdueGrade =
                (t.TrangThai == TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy && dueSup is { } d2 && now > d2) ||
                (t.TrangThai == TrangThaiDeTai.ChoChamBaoCaoCuoiKy &&
                    ((sup?.ThoiGianChot is null && dueSup is { } d3 && now > d3) || (rev?.ThoiGianChot is null && dueRev is { } d4 && now > d4)));
            var canExtend = FinalReportPolicy.CanExtend(MilestoneCodes.FinalReport, t.TrangThai, false).Allowed ||
                FinalReportPolicy.CanExtend(MilestoneCodes.GradeSupervisor, t.TrangThai, false).Allowed;
            return new EligibilityItem(t.MaDeTai, t.TenDeTai, t.Leader ?? "",
                roles.FirstOrDefault(r => r.MaDeTai == t.MaDeTai && r.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)?.Name ?? "",
                roles.FirstOrDefault(r => r.MaDeTai == t.MaDeTai && r.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB)?.Name, t.TrangThai, reportStatus,
                counts.GetValueOrDefault(t.MaDeTai), FinalReportPolicy.MaxSubmissions(maxResubmit), latestLate.GetValueOrDefault(t.MaDeTai),
                dueSubmit, book.Extended(t.MaDeTai, roundId, MilestoneCodes.FinalReport), dueSup,
                book.Extended(t.MaDeTai, roundId, MilestoneCodes.GradeSupervisor), dueRev,
                book.Extended(t.MaDeTai, roundId, MilestoneCodes.GradeReviewer),
                sup is null ? "ChuaCham" : sup.ThoiGianChot is null ? "LuuNhap" : "DaChot",
                rev is null ? "ChuaCham" : rev.ThoiGianChot is null ? "LuuNhap" : "DaChot",
                showScores ? sup?.DiemSo : null, showScores ? rev?.DiemSo : null, overdueSubmit, overdueGrade,
                canExtend && role == VaiTroHeThong.Khoa, FinalReportPolicy.CanDeclareIneligible(t.TrangThai, false).Allowed && role == VaiTroHeThong.Khoa,
                t.TrangThai == TrangThaiDeTai.DuDieuKienBaoVe);
        }).ToArray();

        var summary = new EligibilitySummary(items.Length,
            items.Count(i => i.TrangThaiDeTai == TrangThaiDeTai.DangThucHien),
            items.Count(i => i.TrangThaiDeTai == TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy),
            items.Count(i => i.TrangThaiDeTai == TrangThaiDeTai.ChoChamBaoCaoCuoiKy),
            items.Count(i => i.DuDieuKien), items.Count(i => i.TrangThaiDeTai == TrangThaiDeTai.KhongDuDieuKienBaoVe),
            items.Count(i => i.QuaHanNop || i.QuaHanCham));
        return new EligibilityPage(roundId, summary, items.OrderByDescending(i => i.QuaHanNop || i.QuaHanCham)
            .ThenBy(i => i.DuDieuKien).ThenBy(i => i.TenDeTai).ToArray());
    }

    // ===== Gia hạn cho một đề tài =====

    public async Task ExtendAsync(int topicId, string? milestoneCode, DateTimeOffset? newDeadline, string? reason, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.Khoa) throw Problem(403, "Chỉ Khoa được gia hạn.");
        var code = milestoneCode ?? "";
        var type = MilestoneExtensions.RequestTypeFor(code) ?? throw Problem(422, "Mốc cần gia hạn không hợp lệ.");
        if (newDeadline is null) throw Problem(422, "Cần nhập hạn mới.");
        var why = Trim(reason);
        if (why is null) throw Problem(422, "Cần nhập lý do gia hạn.");
        if (why.Length > FinalReportPolicy.MaxReasonLength) throw Problem(422, $"Lý do không quá {FinalReportPolicy.MaxReasonLength} ký tự.");

        var topic = await db.DeTais.AsNoTracking().Where(t => t.MaDeTai == topicId)
            .Select(t => new { t.MaDeTai, t.MaDot, t.TenDeTai, t.TrangThai, t.DaHuy }).FirstOrDefaultAsync(ct)
            ?? throw Problem(404, "Không tìm thấy đề tài.");
        Require(FinalReportPolicy.CanExtend(code, topic.TrangThai, topic.DaHuy));
        var current = await milestones.GetForTopicAsync(topic.MaDot, code, topicId, ct) ?? throw Problem(409, "Đợt chưa cấu hình mốc này.");
        var periodEnd = await db.DotDangKys.AsNoTracking().Where(d => d.MaDot == topic.MaDot).Select(d => d.NgayKetThuc).FirstAsync(ct);
        var now = clock.GetUtcNow();
        var requested = newDeadline.Value.ToUniversalTime();
        if (!MilestoneExtensions.IsValidExtension(current.Deadline, requested, now, periodEnd))
            throw Problem(422, "Hạn mới phải muộn hơn hạn hiện tại và thời điểm hiện tại, và không vượt ngày kết thúc của đợt.");

        db.YeuCaus.Add(new YeuCau
        {
            LoaiYeuCau = type, MaDot = topic.MaDot, MaDeTai = topicId, MaNguoiGui = actor, LyDo = why, TrangThai = TrangThaiYeuCau.DaDuyet,
            MaNguoiDuyet = actor, NgayGui = now, NgayDuyet = now, HanMoi = requested,
            NoiDungDeXuat = JsonSerializer.Serialize(new { moc = code, hanCu = current.Deadline, hanMoi = requested }, Json)
        });
        Audit(db, actor, topicId, HanhDongNhatKy.Approve, "GiaHan_" + code, new { hanMoi = requested }, now, why, new { hanCu = current.Deadline });

        var supervisor = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.NgayKetThuc == null && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)
            .Select(v => (int?)v.MaGiangVien).FirstOrDefaultAsync(ct);
        var reviewer = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.NgayKetThuc == null && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB &&
                v.GiaiDoanPhanCong == GiaiDoanPhanCong.ChamBaoCao)
            .Select(v => (int?)v.MaGiangVien).FirstOrDefaultAsync(ct);
        var label = code switch
        {
            MilestoneCodes.FinalReport => "nộp báo cáo cuối kỳ",
            MilestoneCodes.GradeSupervisor => "chấm điểm của GVHD",
            _ => "chấm điểm của GVPB"
        };
        var text = $"Khoa gia hạn hạn {label} của đề tài \"{topic.TenDeTai}\" đến {requested.ToOffset(TimeSpan.FromHours(7)):HH:mm dd/MM/yyyy}. Lý do: {why}";
        var recipients = code switch
        {
            MilestoneCodes.FinalReport => (await StudentIdsAsync(db, topicId, ct)).Concat(new[] { supervisor ?? 0 }),
            MilestoneCodes.GradeSupervisor => new[] { supervisor ?? 0 },
            _ => new[] { reviewer ?? 0 }
        };
        foreach (var userId in recipients.Where(id => id != 0).Distinct())
            Notify(db, userId, "Khoa gia hạn", text, topicId, now);
        await db.SaveChangesAsync(ct);
    }

    // ===== Không đủ điều kiện bảo vệ =====

    public async Task DeclareIneligibleAsync(int topicId, string? reason, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.Khoa) throw Problem(403, "Chỉ Khoa xác định không đủ điều kiện bảo vệ.");
        var why = Trim(reason);
        if (why is null) throw Problem(422, "Cần nhập lý do.");
        if (why.Length > FinalReportPolicy.MaxReasonLength) throw Problem(422, $"Lý do không quá {FinalReportPolicy.MaxReasonLength} ký tự.");
        var now = clock.GetUtcNow();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var topic = (await db.DeTais.FromSql($"SELECT * FROM detai WHERE madetai = {topicId} FOR UPDATE").AsNoTracking().ToListAsync(ct))
            .FirstOrDefault() ?? throw Problem(404, "Không tìm thấy đề tài.");
        Require(FinalReportPolicy.CanDeclareIneligible(topic.TrangThai, topic.DaHuy));
        var before = topic.TrangThai;
        var allowed = new[] { TrangThaiDeTai.DangThucHien, TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy, TrangThaiDeTai.ChoChamBaoCaoCuoiKy };
        var moved = await db.DeTais.Where(t => t.MaDeTai == topicId && allowed.Contains(t.TrangThai) && !t.DaHuy)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.TrangThai, TrangThaiDeTai.KhongDuDieuKienBaoVe)
                .SetProperty(t => t.DaLuuTru, true).SetProperty(t => t.NgayLuuTru, now).SetProperty(t => t.NgayCapNhat, now), ct);
        if (moved != 1) throw Problem(409, "Đề tài vừa được xử lý ở nơi khác. Vui lòng tải lại.");
        Audit(db, actor, topicId, HanhDongNhatKy.Reject, "KhongDuDieuKienBaoVe", new { trangThai = TrangThaiDeTai.KhongDuDieuKienBaoVe, khongCamDangKy = true },
            now, why, new { trangThai = before });

        var supervisor = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.NgayKetThuc == null).Select(v => v.MaGiangVien).Distinct().ToListAsync(ct);
        var text = $"Khoa xác định đề tài \"{topic.TenDeTai}\" không đủ điều kiện bảo vệ. Lý do: {why}. Đề tài kết thúc và không phát sinh hạn chế đăng ký.";
        foreach (var userId in (await StudentIdsAsync(db, topicId, ct)).Concat(supervisor).Distinct())
            Notify(db, userId, "Không đủ điều kiện bảo vệ", text, topicId, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
