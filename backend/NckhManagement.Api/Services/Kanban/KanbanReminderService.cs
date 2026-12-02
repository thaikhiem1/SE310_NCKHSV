using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Kanban;

/// <summary>
/// Nhắc hạn Kanban (UC-23): task sắp đến hạn báo người phụ trách; task quá hạn báo người phụ trách, CNĐT và GVHD;
/// sprint đang chạy đã quá ngày kết thúc báo CNĐT và GVHD. Mỗi sự kiện chỉ báo một lần nhờ mã sự kiện
/// (<see cref="ThongBao.MaSuKien"/>, unique theo người nhận và kênh). Chỉ xét đề tài đang thực hiện.
/// </summary>
public sealed class KanbanReminderService(AppDbContext db, TimeProvider clock, ILogger<KanbanReminderService> logger)
{
    private sealed record Pending(int UserId, string Key, string Title, string Content, int TopicId);

    public async Task<int> SweepAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var horizon = now + KanbanPolicy.DueSoonWindow;
        var topics = await db.DeTais.AsNoTracking()
            .Where(t => !t.DaHuy && t.TrangThai == TrangThaiDeTai.DangThucHien)
            .Select(t => new
            {
                t.MaDeTai,
                t.TenDeTai,
                Leader = db.NhomSinhViens.Where(g => g.MaDeTai == t.MaDeTai && !g.DaXoa).Select(g => (int?)g.MaTruongNhom).FirstOrDefault(),
                Supervisor = t.VaiTroGiangViens.Where(v => v.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && v.NgayKetThuc == null)
                    .Select(v => (int?)v.MaGiangVien).FirstOrDefault()
            }).ToDictionaryAsync(t => t.MaDeTai, ct);
        if (topics.Count == 0) return 0;
        var topicIds = topics.Keys.ToList();

        var tasks = await db.CongViecs.AsNoTracking()
            .Where(c => !c.DaXoa && !c.GiaiDoan.DaXoa && topicIds.Contains(c.GiaiDoan.MaDeTai) &&
                c.TrangThai != TrangThaiCongViec.HoanThanh && c.HanChot != null && c.HanChot <= horizon)
            .Select(c => new { c.MaCongViec, c.TieuDe, c.TrangThai, c.HanChot, c.MaNguoiNhan, c.MaNguoiTao, c.GiaiDoan.MaDeTai })
            .ToListAsync(ct);
        var sprints = await db.GiaiDoans.AsNoTracking()
            .Where(p => !p.DaXoa && topicIds.Contains(p.MaDeTai) && p.LoaiGiaiDoan == LoaiGiaiDoan.Sprint &&
                p.TrangThai == TrangThaiGiaiDoan.DangChay && p.NgayKetThuc < now)
            .Select(p => new { p.MaGiaiDoan, p.TenGiaiDoan, p.TrangThai, p.NgayKetThuc, p.MaDeTai })
            .ToListAsync(ct);

        var pending = new List<Pending>();
        foreach (var task in tasks)
        {
            var topic = topics[task.MaDeTai];
            var owner = task.MaNguoiNhan ?? task.MaNguoiTao;
            var kind = KanbanPolicy.TaskReminder(now, task.HanChot, task.TrangThai.ToString());
            var key = KanbanPolicy.TaskReminderKey(task.MaCongViec, task.HanChot!.Value, kind);
            if (kind == KanbanReminder.DueSoon)
                pending.Add(new Pending(owner, key, "Task sắp đến hạn",
                    $"Task \"{task.TieuDe}\" của đề tài \"{topic.TenDeTai}\" đến hạn lúc {Local(task.HanChot.Value)}.", task.MaDeTai));
            else if (kind == KanbanReminder.Overdue)
            {
                var content = $"Task \"{task.TieuDe}\" của đề tài \"{topic.TenDeTai}\" đã quá hạn từ {Local(task.HanChot.Value)}.";
                foreach (var user in new[] { owner, topic.Leader, topic.Supervisor }.OfType<int>().Distinct())
                    pending.Add(new Pending(user, key, "Task quá hạn", content, task.MaDeTai));
            }
        }
        foreach (var sprint in sprints.Where(s => KanbanPolicy.SprintOverdue(now, s.TrangThai, s.NgayKetThuc)))
        {
            var topic = topics[sprint.MaDeTai];
            var key = KanbanPolicy.SprintOverdueKey(sprint.MaGiaiDoan, sprint.NgayKetThuc);
            var content = $"Sprint \"{sprint.TenGiaiDoan}\" của đề tài \"{topic.TenDeTai}\" đã quá ngày kết thúc " +
                $"({Local(sprint.NgayKetThuc)}) nhưng chưa được kết thúc.";
            foreach (var user in new[] { topic.Leader, topic.Supervisor }.OfType<int>().Distinct())
                pending.Add(new Pending(user, key, "Sprint quá hạn", content, sprint.MaDeTai));
        }
        if (pending.Count == 0) return 0;

        var keys = pending.Select(p => p.Key).Distinct().ToList();
        var sent = (await db.ThongBaos.AsNoTracking()
                .Where(n => n.MaSuKien != null && keys.Contains(n.MaSuKien) && n.KenhGui == KenhGuiThongBao.TrongHeThong)
                .Select(n => new { n.MaSuKien, n.MaNguoiDung }).ToListAsync(ct))
            .Select(n => (n.MaSuKien!, n.MaNguoiDung)).ToHashSet();
        var fresh = pending.Where(p => sent.Add((p.Key, p.UserId))).ToList();
        foreach (var item in fresh)
            db.ThongBaos.Add(new ThongBao
            {
                MaNguoiDung = item.UserId,
                MaSuKien = item.Key,
                LoaiThongBao = "NghiepVuNghienCuu",
                KenhGui = KenhGuiThongBao.TrongHeThong,
                TieuDe = item.Title,
                NoiDung = item.Content,
                LoaiDoiTuong = "DeTai",
                MaDoiTuong = item.TopicId,
                TrangThaiGui = TrangThaiGuiThongBao.DaGui,
                DaDoc = false,
                NgayGui = now,
                NgayTao = now
            });
        if (fresh.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Kanban reminders sent: {Count}", fresh.Count);
        }
        return fresh.Count;
    }

    private static string Local(DateTimeOffset value) => value.ToOffset(TimeSpan.FromHours(7)).ToString("HH:mm dd/MM/yyyy");
}

/// <summary>Quét nhắc hạn Kanban định kỳ. Lỗi một lần quét chỉ ghi log, lần sau quét lại (idempotent nhờ mã sự kiện).</summary>
public sealed class KanbanReminderWorker(IServiceScopeFactory scopes, ILogger<KanbanReminderWorker> logger) : BackgroundService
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
                await scope.ServiceProvider.GetRequiredService<KanbanReminderService>().SweepAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Kanban reminder sweep failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
