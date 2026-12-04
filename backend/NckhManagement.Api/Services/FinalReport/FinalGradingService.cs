using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Outlines;
using static NckhManagement.Api.Services.FinalReport.FinalReportSupport;

namespace NckhManagement.Api.Services.FinalReport;

/// <summary>
/// Chấm điểm trước bảo vệ (UC-28, UC-29) và phân công GVPB chấm báo cáo. GVHD chấm quá trình, GVPB chấm báo cáo; mỗi người
/// một điểm tổng 0–10 kèm nhận xét, lưu nháp được và khóa khi chốt. Hai người không thấy điểm của nhau. Khi báo cáo đã duyệt
/// và cả hai điểm đã chốt, đề tài vẫn ở <c>ChoChamBaoCaoCuoiKy</c> chờ Khoa duyệt (không tự chuyển sang <c>DuDieuKienBaoVe</c>).
/// </summary>
public sealed class FinalGradingService(
    AppDbContext db, IMilestoneProvider milestones, FinalReportAccessService accessService, FinalReportService reports,
    TimeProvider clock)
{
    private sealed record ScoreRow(
        int MaDiem, string LoaiDiem, decimal DiemSo, string? NhanXet, DateTimeOffset ThoiGianNhap, DateTimeOffset? ThoiGianChot,
        int MaNguoiCham, string Nguoi);

    private static readonly string[] ListedStatuses =
    [
        TrangThaiDeTai.DangThucHien, TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy, TrangThaiDeTai.ChoChamBaoCaoCuoiKy, TrangThaiDeTai.DuDieuKienBaoVe,
        TrangThaiDeTai.DaXepLichBaoVe
    ];

    private async Task<List<ScoreRow>> ScoresAsync(int topicId, CancellationToken ct) =>
        await db.DiemDanhGias.AsNoTracking()
            .Where(d => d.MaDeTai == topicId && (d.LoaiDiem == FinalReportPolicy.ScoreSupervisor || d.LoaiDiem == FinalReportPolicy.ScoreReviewer))
            .Select(d => new ScoreRow(d.MaDiem, d.LoaiDiem, d.DiemSo, d.NhanXet, d.ThoiGianNhap, d.ThoiGianChot, d.MaNguoiCham, d.NguoiCham.HoTen))
            .ToListAsync(ct);

    private static ScoreView? ToView(ScoreRow? row, string type) =>
        row is null ? null : new ScoreView(type, row.DiemSo, row.NhanXet, row.ThoiGianChot is not null, row.ThoiGianNhap, row.ThoiGianChot, row.Nguoi);

    private static string ScoreState(ScoreRow? row) => row is null ? "ChuaCham" : row.ThoiGianChot is null ? "LuuNhap" : "DaChot";

    private static string? OwnType(TopicAccess access) =>
        access.IsSupervisor ? FinalReportPolicy.ScoreSupervisor : access.IsReviewer ? FinalReportPolicy.ScoreReviewer : null;

    private async Task<(DateTimeOffset? Deadline, bool Extended)> DeadlineAsync(TopicAccess access, string type, CancellationToken ct)
    {
        var code = FinalReportPolicy.MilestoneForScore(type);
        var effective = await milestones.GetForTopicAsync(access.MaDot, code, access.TopicId, ct);
        var baseInfo = await milestones.GetAsync(access.MaDot, code, ct);
        return (effective?.Deadline, effective is not null && baseInfo is not null && effective.Deadline > baseInfo.Deadline);
    }

    // ===== Danh sách =====

    /// <summary>Đề tài GVHD hướng dẫn đã đến giai đoạn báo cáo cuối kỳ (kèm trạng thái điểm của chính mình).</summary>
    public Task<GradingListItem[]> SupervisorListAsync(int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên hướng dẫn xem danh sách này.");
        return ListAsync(actor, FinalReportPolicy.ScoreSupervisor, ct);
    }

    /// <summary>Đề tài GVPB được phân công chấm báo cáo; chỉ hiện sau khi GVHD đã duyệt báo cáo.</summary>
    public Task<GradingListItem[]> ReviewerListAsync(int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ giảng viên phản biện xem danh sách này.");
        return ListAsync(actor, FinalReportPolicy.ScoreReviewer, ct);
    }

    private async Task<GradingListItem[]> ListAsync(int actor, string type, CancellationToken ct)
    {
        var isSupervisor = type == FinalReportPolicy.ScoreSupervisor;
        var statuses = isSupervisor ? ListedStatuses
            : ListedStatuses.Where(s => s is not (TrangThaiDeTai.DangThucHien or TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy)).ToArray();
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => !t.DaHuy && statuses.Contains(t.TrangThai) && t.VaiTroGiangViens.Any(v =>
                v.MaGiangVien == actor && v.NgayKetThuc == null &&
                (isSupervisor
                    ? v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD
                    : v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.GiaiDoanPhanCong == GiaiDoanPhanCong.ChamBaoCao)))
            .Select(t => new
            {
                t.MaDeTai, t.TenDeTai, t.TrangThai, t.MaDot,
                Leader = db.NhomSinhViens.Where(g => g.MaDeTai == t.MaDeTai && !g.DaXoa)
                    .Select(g => g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")").FirstOrDefault()
            }).ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var status = await reports.ReportStatusesAsync(ids, ct);
        var scores = await db.DiemDanhGias.AsNoTracking()
            .Where(d => ids.Contains(d.MaDeTai) && (d.LoaiDiem == FinalReportPolicy.ScoreSupervisor || d.LoaiDiem == FinalReportPolicy.ScoreReviewer))
            .Select(d => new { d.MaDeTai, d.LoaiDiem, d.DiemSo, d.ThoiGianChot }).ToListAsync(ct);

        var items = new List<GradingListItem>();
        foreach (var t in topics)
        {
            var own = scores.FirstOrDefault(s => s.MaDeTai == t.MaDeTai && s.LoaiDiem == type);
            var code = FinalReportPolicy.MilestoneForScore(type);
            var effective = await milestones.GetForTopicAsync(t.MaDot, code, t.MaDeTai, ct);
            var baseInfo = await milestones.GetAsync(t.MaDot, code, ct);
            var window = await milestones.CheckForTopicAsync(t.MaDot, code, t.MaDeTai, ct);
            var canGrade = FinalReportPolicy.CanGrade(type, t.TrangThai, false, own?.ThoiGianChot is not null, window).Allowed;
            items.Add(new GradingListItem(t.MaDeTai, t.TenDeTai, t.Leader ?? "", t.TrangThai, status.GetValueOrDefault(t.MaDeTai, FinalReportPolicy.NotSubmitted),
                effective?.Deadline, effective is not null && baseInfo is not null && effective.Deadline > baseInfo.Deadline,
                own is null ? "ChuaCham" : own.ThoiGianChot is null ? "LuuNhap" : "DaChot", own?.DiemSo,
                scores.Any(s => s.MaDeTai == t.MaDeTai && s.LoaiDiem == FinalReportPolicy.ScoreSupervisor && s.ThoiGianChot != null),
                scores.Any(s => s.MaDeTai == t.MaDeTai && s.LoaiDiem == FinalReportPolicy.ScoreReviewer && s.ThoiGianChot != null), canGrade));
        }
        return items.OrderBy(i => i.TrangThaiDeTai == TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy ? 0 : i.CoTheCham ? 1 : 2)
            .ThenBy(i => i.HanCham).ThenBy(i => i.TenDeTai).ToArray();
    }

    // ===== Chi tiết một đề tài =====

    public async Task<GradingView> ViewAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        var access = await LoadGraderAccessAsync(topicId, actor, role, ct);
        return await BuildViewAsync(access, ct);
    }

    /// <summary>Sinh viên chưa được xem điểm; GVPB chỉ vào sau khi GVHD duyệt báo cáo.</summary>
    private async Task<TopicAccess> LoadGraderAccessAsync(int topicId, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role == VaiTroHeThong.SinhVien) throw Problem(403, "Điểm chỉ hiển thị cho sinh viên sau khi Khoa công bố kết quả.");
        var access = await accessService.LoadAsync(topicId, actor, role, ct);
        if (access.IsReviewer && !access.IsSupervisor && !access.ReviewerMayRead)
            throw Problem(403, "GVPB chỉ chấm sau khi giảng viên hướng dẫn duyệt báo cáo cuối kỳ.");
        return access;
    }

    private async Task<GradingView> BuildViewAsync(TopicAccess access, CancellationToken ct)
    {
        var scores = await ScoresAsync(access.TopicId, ct);
        var supervisor = scores.FirstOrDefault(s => s.LoaiDiem == FinalReportPolicy.ScoreSupervisor);
        var reviewer = scores.FirstOrDefault(s => s.LoaiDiem == FinalReportPolicy.ScoreReviewer);
        var reportStatus = (await reports.ReportStatusesAsync([access.TopicId], ct)).GetValueOrDefault(access.TopicId, FinalReportPolicy.NotSubmitted);
        var type = OwnType(access);
        var vai = access.IsSupervisor ? "GVHD" : access.IsReviewer ? "GVPB" : access.Role == VaiTroHeThong.Khoa ? "Khoa" : "Admin";

        var canGrade = false;
        string? reason = null;
        DateTimeOffset? deadline = null;
        var extended = false;
        if (type is not null)
        {
            var own = type == FinalReportPolicy.ScoreSupervisor ? supervisor : reviewer;
            var window = await milestones.CheckForTopicAsync(access.MaDot, FinalReportPolicy.MilestoneForScore(type), access.TopicId, ct);
            var check = FinalReportPolicy.CanGrade(type, access.TrangThai, access.Cancelled, own?.ThoiGianChot is not null, window);
            canGrade = check.Allowed;
            reason = check.Error;
            (deadline, extended) = await DeadlineAsync(access, type, ct);
        }

        var names = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == access.TopicId && v.NgayKetThuc == null &&
                (v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD || (v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.GiaiDoanPhanCong == GiaiDoanPhanCong.ChamBaoCao)))
            .Select(v => new { v.LoaiVaiTro, Name = v.GiangVien.HoTen + " (" + v.GiangVien.MaSo + ")" }).ToListAsync(ct);
        var isKhoa = access.Role == VaiTroHeThong.Khoa;
        var mine = type is null ? null : ToView(type == FinalReportPolicy.ScoreSupervisor ? supervisor : reviewer, type);
        return new GradingView(access.TopicId, access.TenDeTai, access.TrangThai, reportStatus, vai, canGrade, reason, deadline, extended,
            supervisor?.ThoiGianChot is not null, reviewer?.ThoiGianChot is not null,
            names.FirstOrDefault(n => n.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD)?.Name,
            names.FirstOrDefault(n => n.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB)?.Name, mine,
            isKhoa ? ToView(supervisor, FinalReportPolicy.ScoreSupervisor) : null,
            isKhoa ? ToView(reviewer, FinalReportPolicy.ScoreReviewer) : null);
    }

    // ===== Lưu nháp và chốt điểm =====

    public async Task<SaveScoreResult> SaveAsync(
        int topicId, decimal? score, string? comment, bool lockScore, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.GiangVien) throw Problem(403, "Chỉ GVHD hoặc GVPB của đề tài được chấm điểm.");
        var access = await accessService.LoadAsync(topicId, actor, role, ct);
        var type = OwnType(access) ?? throw Problem(403, "Bạn không phải GVHD hoặc GVPB chấm báo cáo của đề tài này.");
        Require(FinalReportPolicy.ValidateScore(score, comment, out var rounded));
        var note = Trim(comment)!;

        var now = clock.GetUtcNow();
        var awaitingFaculty = false;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            // Khóa dòng đề tài: hai người chốt cùng lúc phải tuần tự để chỉ một lần báo Khoa là đã đủ hai điểm.
            var topic = (await db.DeTais.FromSql($"SELECT * FROM detai WHERE madetai = {topicId} FOR UPDATE").AsNoTracking().ToListAsync(ct))
                .FirstOrDefault() ?? throw Problem(404, "Không tìm thấy đề tài.");
            var rows = await db.DiemDanhGias
                .Where(d => d.MaDeTai == topicId && (d.LoaiDiem == FinalReportPolicy.ScoreSupervisor || d.LoaiDiem == FinalReportPolicy.ScoreReviewer))
                .ToListAsync(ct);
            var own = rows.FirstOrDefault(r => r.LoaiDiem == type);
            var window = await milestones.CheckForTopicAsync(topic.MaDot, FinalReportPolicy.MilestoneForScore(type), topicId, ct);
            Require(FinalReportPolicy.CanGrade(type, topic.TrangThai, topic.DaHuy, own?.ThoiGianChot is not null, window));

            object? before = own is null ? null : new { own.DiemSo, own.NhanXet, daChot = own.ThoiGianChot is not null, nguoiCham = own.MaNguoiCham };
            if (own is null)
            {
                own = new DiemDanhGia { MaDeTai = topicId, LoaiDiem = type, MaNguoiCham = actor, ThoiGianNhap = now };
                db.DiemDanhGias.Add(own);
            }
            own.MaNguoiCham = actor;
            own.DiemSo = rounded;
            own.NhanXet = note;
            own.DiemLiet = false;
            own.LyDoDiemLiet = null;
            own.ThoiGianNhap = now;
            if (lockScore) own.ThoiGianChot = now;

            Audit(db, actor, topicId, lockScore ? HanhDongNhatKy.Lock : HanhDongNhatKy.Update,
                lockScore ? (type == FinalReportPolicy.ScoreSupervisor ? "ChotDiemGVHD" : "ChotDiemGVPB")
                          : (type == FinalReportPolicy.ScoreSupervisor ? "LuuNhapDiemGVHD" : "LuuNhapDiemGVPB"),
                new { diemSo = rounded, daChot = lockScore }, now, null, before);

            // Đủ hai điểm đã chốt: đề tài KHÔNG tự chuyển trạng thái, chờ Khoa duyệt cho bảo vệ. Độ lệch chỉ để cảnh báo Khoa.
            if (lockScore)
            {
                var other = rows.FirstOrDefault(r => r.LoaiDiem != type && r.ThoiGianChot is not null);
                if (other is not null && FinalReportPolicy.IsReadyForFacultyApproval(topic.TrangThai == TrangThaiDeTai.ChoChamBaoCaoCuoiKy, true, true))
                {
                    awaitingFaculty = true;
                    var rule = await db.CauHinhDots.AsNoTracking().Where(c => c.MaDot == topic.MaDot)
                        .Select(c => new { c.NguongChenhLechDiem, c.DiemDat }).FirstOrDefaultAsync(ct);
                    var supervisorScore = type == FinalReportPolicy.ScoreSupervisor ? rounded : other.DiemSo;
                    var reviewerScore = type == FinalReportPolicy.ScoreSupervisor ? other.DiemSo : rounded;
                    var assessment = FinalReportPolicy.Assess(supervisorScore, reviewerScore, rule?.DiemDat ?? 0m, rule?.NguongChenhLechDiem ?? 0m);
                    Audit(db, null, topicId, HanhDongNhatKy.Update, "DuHaiDiemChoKhoaDuyet",
                        new { doLech = assessment.Gap, nguong = rule?.NguongChenhLechDiem, diemDat = rule?.DiemDat, ketLuan = assessment.Verdict }, now,
                        "GVHD và GVPB đã chốt đủ điểm, chờ Khoa duyệt cho bảo vệ.");
                    var warning = assessment.Verdict == FinalReportPolicy.VerdictConsensus ? ""
                        : " " + FinalReportPolicy.VerdictMessage(assessment.Verdict) +
                          (assessment.Verdict == FinalReportPolicy.VerdictBothFail ? " Khoa cần mở khóa điểm để chấm lại hoặc xác định không đủ điều kiện."
                              : " Cần xem lại trước khi duyệt.");
                    foreach (var userId in await FacultyIdsAsync(db, ct))
                        Notify(db, userId, "Đề tài chờ duyệt cho bảo vệ",
                            $"Đề tài \"{topic.TenDeTai}\" đã đủ điểm GVHD và GVPB, chờ Khoa duyệt cho bảo vệ.{warning}", topicId, now);
                }
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        var fresh = await accessService.LoadAsync(topicId, actor, role, ct);
        return new SaveScoreResult(await BuildViewAsync(fresh, ct), awaitingFaculty);
    }

    // ===== Phân công GVPB chấm báo cáo (Khoa, K04) =====

    public async Task<FinalReviewerItem[]> ReviewerAssignmentsAsync(int? roundId, VaiTroHeThong role, CancellationToken ct)
    {
        if (role is not (VaiTroHeThong.Khoa or VaiTroHeThong.Admin)) throw Problem(403, "Chỉ Khoa xem danh sách phân công GVPB.");
        var statuses = new[] { TrangThaiDeTai.DangThucHien, TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy, TrangThaiDeTai.ChoChamBaoCaoCuoiKy };
        var query = db.DeTais.AsNoTracking().Where(t => !t.DaHuy && t.KhoaNhomVaGVHD && statuses.Contains(t.TrangThai));
        if (roundId is { } round) query = query.Where(t => t.MaDot == round);
        var topics = await query.OrderBy(t => t.TenDeTai).Take(300).Select(t => new
        {
            t.MaDeTai, t.TenDeTai, t.TrangThai,
            Leader = db.NhomSinhViens.Where(g => g.MaDeTai == t.MaDeTai && !g.DaXoa)
                .Select(g => g.TruongNhom.HoTen + " (" + g.TruongNhom.MaSo + ")").FirstOrDefault()
        }).ToListAsync(ct);
        if (topics.Count == 0) return [];
        var ids = topics.Select(t => t.MaDeTai).ToList();
        var roles = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => ids.Contains(v.MaDeTai) && v.NgayKetThuc == null)
            .Select(v => new { v.MaDeTai, v.LoaiVaiTro, v.GiaiDoanPhanCong, v.MaGiangVien, Name = v.GiangVien.HoTen + " (" + v.GiangVien.MaSo + ")" })
            .ToListAsync(ct);
        var locked = await db.DiemDanhGias.AsNoTracking()
            .Where(d => ids.Contains(d.MaDeTai) && d.LoaiDiem == FinalReportPolicy.ScoreReviewer && d.ThoiGianChot != null)
            .Select(d => d.MaDeTai).ToListAsync(ct);
        return topics.Select(t =>
        {
            var gvhd = roles.FirstOrDefault(r => r.MaDeTai == t.MaDeTai && r.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD);
            var gvpb = roles.FirstOrDefault(r => r.MaDeTai == t.MaDeTai && r.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB);
            return new FinalReviewerItem(t.MaDeTai, t.TenDeTai, t.TrangThai, t.Leader ?? "", gvhd?.Name ?? "", gvhd?.MaGiangVien ?? 0,
                gvpb?.MaGiangVien, gvpb?.Name, gvpb?.GiaiDoanPhanCong.ToString(), locked.Contains(t.MaDeTai), !locked.Contains(t.MaDeTai));
        }).OrderBy(i => i.GiaiDoanGVPB == nameof(GiaiDoanPhanCong.ChamBaoCao) ? 1 : 0).ThenBy(i => i.TenDeTai).ToArray();
    }

    public async Task AssignReviewerAsync(int topicId, int reviewerId, string? reason, int actor, VaiTroHeThong role, CancellationToken ct)
    {
        if (role != VaiTroHeThong.Khoa) throw Problem(403, "Chỉ Khoa được phân công GVPB chấm báo cáo.");
        var why = Trim(reason);
        if (why is { Length: > FinalReportPolicy.MaxReasonLength }) throw Problem(422, $"Lý do không quá {FinalReportPolicy.MaxReasonLength} ký tự.");
        var now = clock.GetUtcNow();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var topic = (await db.DeTais.FromSql($"SELECT * FROM detai WHERE madetai = {topicId} FOR UPDATE").AsNoTracking().ToListAsync(ct))
            .FirstOrDefault() ?? throw Problem(404, "Không tìm thấy đề tài.");
        var supervisorId = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
            .Select(v => v.MaGiangVien).FirstOrDefaultAsync(ct);
        if (supervisorId <= 0) throw Problem(409, "Đề tài chưa có GVHD đang hiệu lực.");
        var locked = await db.DiemDanhGias.AnyAsync(d => d.MaDeTai == topicId && d.LoaiDiem == FinalReportPolicy.ScoreReviewer && d.ThoiGianChot != null, ct);
        Require(FinalReportPolicy.CanAssignReviewer(topic.TrangThai, topic.DaHuy, supervisorId, reviewerId, locked));
        if (!await db.NguoiDungs.AnyAsync(u => u.MaNguoiDung == reviewerId && u.VaiTroHeThong == VaiTroHeThong.GiangVien && !u.DaKhoa && !u.DaXoa, ct))
            throw Problem(422, "Giảng viên được chọn không hợp lệ hoặc đã bị khóa.");

        var current = await db.VaiTroGiangViens.AsNoTracking()
            .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null)
            .Select(v => new { v.MaGiangVien, v.GiaiDoanPhanCong }).FirstOrDefaultAsync(ct);
        var samePerson = current?.MaGiangVien == reviewerId;
        if (samePerson && current!.GiaiDoanPhanCong == GiaiDoanPhanCong.ChamBaoCao)
            throw Problem(409, "Giảng viên này đang là GVPB chấm báo cáo của đề tài.");
        if (current is not null && !samePerson && why is null) throw Problem(422, "Cần nhập lý do khi đổi GVPB.");

        // Mỗi đề tài chỉ có một GVPB đang hiệu lực: kết thúc dòng cũ rồi thêm dòng giai đoạn chấm báo cáo.
        var note = why ?? "Xác nhận GVPB chấm báo cáo cuối kỳ";
        if (current is not null)
            await db.VaiTroGiangViens
                .Where(v => v.MaDeTai == topicId && v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.NgayKetThuc, now).SetProperty(v => v.LyDoThayDoi, note), ct);
        db.VaiTroGiangViens.Add(new VaiTroGiangVien
        {
            MaDeTai = topicId, MaGiangVien = reviewerId, LoaiVaiTro = LoaiVaiTroGiangVien.GVPB,
            GiaiDoanPhanCong = GiaiDoanPhanCong.ChamBaoCao, MaNguoiPhanCong = actor, NgayPhanCong = now
        });
        // Điểm nháp của GVPB cũ không chuyển cho người mới (điểm đã chốt thì đã bị chặn ở trên).
        if (current is not null && !samePerson)
            await db.DiemDanhGias.Where(d => d.MaDeTai == topicId && d.LoaiDiem == FinalReportPolicy.ScoreReviewer && d.ThoiGianChot == null)
                .ExecuteDeleteAsync(ct);
        Audit(db, actor, topicId, HanhDongNhatKy.Update, "PhanCongGVPBChamBaoCao",
            new { gvpbMoi = reviewerId, trangThaiDeTai = topic.TrangThai }, now, note, current is null ? null : new { gvpbCu = current.MaGiangVien });

        Notify(db, reviewerId, "Phân công chấm báo cáo cuối kỳ",
            topic.TrangThai == TrangThaiDeTai.ChoChamBaoCaoCuoiKy
                ? $"Bạn được phân công chấm báo cáo cuối kỳ của đề tài \"{topic.TenDeTai}\". Báo cáo đã sẵn sàng để chấm."
                : $"Bạn được phân công chấm báo cáo cuối kỳ của đề tài \"{topic.TenDeTai}\". Bạn sẽ chấm sau khi GVHD duyệt báo cáo.", topicId, now);
        if (current is not null && !samePerson)
            Notify(db, current.MaGiangVien, "Không còn phụ trách chấm báo cáo",
                $"Bạn không còn là GVPB chấm báo cáo cuối kỳ của đề tài \"{topic.TenDeTai}\".", topicId, now);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
