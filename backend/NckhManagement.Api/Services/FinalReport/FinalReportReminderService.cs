using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Outlines;
using static NckhManagement.Api.Services.FinalReport.FinalReportSupport;

namespace NckhManagement.Api.Services.FinalReport;

/// <summary>
/// Nhắc hạn giai đoạn báo cáo cuối kỳ (UC-30, UC-48): nhóm khi sắp đến hạn nộp (T-7, T-3, T-1), GVHD khi sắp đến hạn duyệt và chấm,
/// GVPB khi sắp đến hạn chấm; khi quá hạn thì báo cả Khoa để gia hạn hoặc xác định không đủ điều kiện. Khoa cũng được báo một lần
/// khi đề tài đã vào bước duyệt hoặc chấm mà chưa có GVPB chấm báo cáo. Mỗi sự kiện chỉ gửi một lần cho mỗi người nhận
/// (mã sự kiện gồm cả hạn chót, nên được gia hạn thì nhắc lại theo hạn mới).
/// </summary>
public sealed class FinalReportReminderService(
    AppDbContext db, FinalReportService reports, TimeProvider clock, ILogger<FinalReportReminderService> logger)
{
    private sealed record Pending(int UserId, string Key, string Title, string Content, int TopicId);

    public async Task<int> SweepAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var statuses = new[] { TrangThaiDeTai.DangThucHien, TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy, TrangThaiDeTai.ChoChamBaoCaoCuoiKy };
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => !t.DaHuy && t.KhoaNhomVaGVHD && statuses.Contains(t.TrangThai))
            .Select(t => new
            {
                t.MaDeTai, t.MaDot, t.TenDeTai, t.TrangThai,
                Supervisor = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
                    .Select(v => (int?)v.MaGiangVien).FirstOrDefault(),
                Reviewer = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVPB && v.NgayKetThuc == null &&
                    v.GiaiDoanPhanCong == GiaiDoanPhanCong.ChamBaoCao).Select(v => (int?)v.MaGiangVien).FirstOrDefault()
            }).ToListAsync(ct);
        if (topics.Count == 0) return 0;

        var ids = topics.Select(t => t.MaDeTai).ToList();
        var book = await FinalDeadlines.LoadAsync(db, topics.Select(t => t.MaDot).Distinct().ToList(), ids, ct);
        var reportStatus = await reports.ReportStatusesAsync(ids, ct);
        var locked = (await db.DiemDanhGias.AsNoTracking()
                .Where(d => ids.Contains(d.MaDeTai) && d.ThoiGianChot != null &&
                    (d.LoaiDiem == FinalReportPolicy.ScoreSupervisor || d.LoaiDiem == FinalReportPolicy.ScoreReviewer))
                .Select(d => new { d.MaDeTai, d.LoaiDiem }).ToListAsync(ct))
            .Select(d => (d.MaDeTai, d.LoaiDiem)).ToHashSet();
        var groups = await db.NhomSinhViens.AsNoTracking().Where(g => g.MaDeTai != null && ids.Contains(g.MaDeTai.Value) && !g.DaXoa)
            .Select(g => new
            {
                MaDeTai = g.MaDeTai!.Value, g.MaTruongNhom,
                Members = g.ThanhVienNhoms.Where(m => m.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(m => m.MaSinhVien).ToList()
            }).ToListAsync(ct);
        var faculty = await FacultyIdsAsync(db, ct);

        var pending = new List<Pending>();
        void AddAll(IEnumerable<int> users, string key, string title, string content, int topicId)
        {
            foreach (var user in users.Where(u => u != 0).Distinct()) pending.Add(new Pending(user, key, title, content, topicId));
        }

        foreach (var t in topics)
        {
            var students = groups.Where(g => g.MaDeTai == t.MaDeTai).SelectMany(g => g.Members.Append(g.MaTruongNhom)).Distinct().ToList();
            var status = reportStatus.GetValueOrDefault(t.MaDeTai, FinalReportPolicy.NotSubmitted);
            var name = $"\"{t.TenDeTai}\"";

            // Nhóm: nộp hoặc nộp lại báo cáo cuối kỳ.
            if (t.TrangThai == TrangThaiDeTai.DangThucHien && status is FinalReportPolicy.NotSubmitted or FinalReportPolicy.NeedsRevision &&
                book.Effective(t.MaDeTai, t.MaDot, MilestoneCodes.FinalReport) is { } submitDue)
            {
                var step = status == FinalReportPolicy.NeedsRevision ? "nộp lại báo cáo cuối kỳ" : "nộp báo cáo cuối kỳ";
                Schedule(now, submitDue, t.MaDeTai, MilestoneCodes.FinalReport, "n", students, faculty,
                    $"Sắp đến hạn {step}", $"Đề tài {name} còn {{0}} ngày đến hạn {step}.",
                    $"Quá hạn {step}", $"Đề tài {name} đã quá hạn {step}. Khoa cần gia hạn hoặc xác định không đủ điều kiện bảo vệ.",
                    $"Đề tài {name} đã quá hạn {step}.", AddAll);
            }

            // GVHD: duyệt báo cáo (ChoGVHDDuyet) rồi chấm điểm quá trình.
            var supervisorPending = t.TrangThai == TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy ||
                (t.TrangThai == TrangThaiDeTai.ChoChamBaoCaoCuoiKy && !locked.Contains((t.MaDeTai, FinalReportPolicy.ScoreSupervisor)));
            if (supervisorPending && t.Supervisor is { } supervisor &&
                book.Effective(t.MaDeTai, t.MaDot, MilestoneCodes.GradeSupervisor) is { } supDue)
            {
                var step = t.TrangThai == TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy ? "duyệt báo cáo cuối kỳ" : "chấm điểm quá trình";
                Schedule(now, supDue, t.MaDeTai, MilestoneCodes.GradeSupervisor, t.TrangThai == TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy ? "d" : "c",
                    [supervisor], faculty, $"Sắp đến hạn {step}", $"Đề tài {name} còn {{0}} ngày đến hạn {step}.",
                    $"Quá hạn {step}", $"GVHD chưa {step} của đề tài {name} và đã quá hạn. Khoa cần gia hạn hoặc xác định không đủ điều kiện bảo vệ.",
                    $"Bạn đã quá hạn {step} của đề tài {name}.", AddAll);
            }

            // GVPB: chấm báo cáo.
            if (t.TrangThai == TrangThaiDeTai.ChoChamBaoCaoCuoiKy && !locked.Contains((t.MaDeTai, FinalReportPolicy.ScoreReviewer)) &&
                t.Reviewer is { } reviewer && book.Effective(t.MaDeTai, t.MaDot, MilestoneCodes.GradeReviewer) is { } revDue)
                Schedule(now, revDue, t.MaDeTai, MilestoneCodes.GradeReviewer, "c", [reviewer], faculty,
                    "Sắp đến hạn chấm báo cáo", $"Đề tài {name} còn {{0}} ngày đến hạn chấm báo cáo cuối kỳ.",
                    "Quá hạn chấm báo cáo", $"GVPB chưa chấm báo cáo cuối kỳ của đề tài {name} và đã quá hạn. Khoa cần gia hạn hoặc đổi người chấm.",
                    $"Bạn đã quá hạn chấm báo cáo cuối kỳ của đề tài {name}.", AddAll);

            // Khoa: chưa có GVPB chấm báo cáo khi đã vào bước duyệt hoặc chấm.
            if (t.Reviewer is null && t.TrangThai is TrangThaiDeTai.ChoGVHDDuyetBaoCaoCuoiKy or TrangThaiDeTai.ChoChamBaoCaoCuoiKy)
                AddAll(faculty, $"bccuoiky:{t.MaDeTai}:noreviewer", "Chưa có GVPB chấm báo cáo",
                    $"Đề tài {name} đã nộp báo cáo cuối kỳ nhưng chưa phân công GVPB chấm báo cáo.", t.MaDeTai);
        }
        if (pending.Count == 0) return 0;

        var keys = pending.Select(p => p.Key).Distinct().ToList();
        var sent = (await db.ThongBaos.AsNoTracking()
                .Where(n => n.MaSuKien != null && keys.Contains(n.MaSuKien) && n.KenhGui == KenhGuiThongBao.TrongHeThong)
                .Select(n => new { n.MaSuKien, n.MaNguoiDung }).ToListAsync(ct))
            .Select(n => (n.MaSuKien!, n.MaNguoiDung)).ToHashSet();
        var fresh = pending.Where(p => sent.Add((p.Key, p.UserId))).ToList();
        foreach (var item in fresh) Notify(db, item.UserId, item.Title, item.Content, item.TopicId, now, item.Key);
        if (fresh.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Final report reminders sent: {Count}", fresh.Count);
        }
        return fresh.Count;
    }

    /// <summary>Lên lịch nhắc T-7/T-3/T-1 cho người phụ trách và cảnh báo quá hạn cho người phụ trách và Khoa.</summary>
    private void Schedule(
        DateTimeOffset now, DateTimeOffset due, int topicId, string milestone, string phase, IEnumerable<int> owners, IEnumerable<int> faculty,
        string soonTitle, string soonTemplate, string lateTitle, string lateFacultyText, string lateOwnerText,
        Action<IEnumerable<int>, string, string, string, int> add)
    {
        if (FinalReportPolicy.ReminderDay(now, due) is { } days)
            add(owners, FinalReportPolicy.ReminderKey("bccuoiky", topicId, milestone, due, $"T{days}{phase}"), soonTitle,
                string.Format(soonTemplate, days), topicId);
        else if (now > due)
        {
            var key = FinalReportPolicy.ReminderKey("bccuoiky", topicId, milestone, due, $"late{phase}");
            add(owners, key, lateTitle, lateOwnerText, topicId);
            add(faculty, key, lateTitle, lateFacultyText, topicId);
        }
    }
}

/// <summary>Quét nhắc hạn báo cáo cuối kỳ định kỳ. Lỗi một lần quét chỉ ghi log, lần sau quét lại (idempotent nhờ mã sự kiện).</summary>
public sealed class FinalReportReminderWorker(IServiceScopeFactory scopes, ILogger<FinalReportReminderWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<FinalReportReminderService>().SweepAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Final report reminder sweep failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
