using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Models.DTOs.Notifications;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Notifications;

namespace NckhManagement.Api.Services.DefenseScheduling;

public sealed class ScheduleNotificationService(AppDbContext db, NotificationSender sender)
{
    public const short MaxAttempts = 3;
    public const string NotificationType = "LICH_BAO_VE";

    public async Task<IReadOnlyList<NotificationFailureDto>> FailuresAsync(int roundId,
        CancellationToken ct)
    {
        var scheduleIds = await db.LichBaoVes.AsNoTracking().Where(x => x.HoiDong.MaDot == roundId)
            .Select(x => (long?)x.MaLich).ToArrayAsync(ct);
        return await db.ThongBaos.AsNoTracking().Where(x => x.LoaiThongBao == NotificationType &&
                x.TrangThaiGui == TrangThaiGuiThongBao.Loi && x.MaDoiTuong.HasValue &&
                scheduleIds.Contains(x.MaDoiTuong))
            .OrderByDescending(x => x.NgayTao).Select(x => new NotificationFailureDto(
                x.MaThongBao, x.MaNguoiDung, x.NguoiDung.HoTen, x.TieuDe, x.SoLanThu,
                x.LoiGui, x.NgayTao)).ToListAsync(ct);
    }

    public async Task SendScheduleAsync(int scheduleId, string reason, int? onlyRecipientId,
        CancellationToken ct)
    {
        var schedule = await db.LichBaoVes.Include(x => x.DeTai).Include(x => x.HoiDong)
            .SingleAsync(x => x.MaLich == scheduleId, ct);
        var recipients = onlyRecipientId.HasValue
            ? [onlyRecipientId.Value]
            : await RecipientIdsAsync(schedule.MaHoiDong, schedule.MaDeTai, ct);
        var users = await db.NguoiDungs.Where(x => recipients.Contains(x.MaNguoiDung) &&
            !x.DaXoa && !x.DaKhoa).ToListAsync(ct);
        foreach (var user in users)
        {
            var eventKey = $"schedule:{schedule.MaLich}:v{schedule.PhienBan}:{reason}:{user.MaNguoiDung}";
            var notification = await db.ThongBaos.SingleOrDefaultAsync(x => x.MaSuKien == eventKey, ct);
            if (notification is null)
            {
                notification = new ThongBao
                {
                    MaNguoiDung = user.MaNguoiDung, LoaiThongBao = NotificationType,
                    KenhGui = KenhGuiThongBao.TrongHeThong, TieuDe = reason,
                    NoiDung = $"Lịch bảo vệ “{schedule.DeTai.TenDeTai}” tại {schedule.PhongBaoVe}, " +
                              $"từ {schedule.ThoiGianBatDau:O} đến {schedule.ThoiGianKetThuc:O}.",
                    LoaiDoiTuong = "LichBaoVe", MaDoiTuong = schedule.MaLich,
                    MaSuKien = eventKey, TrangThaiGui = TrangThaiGuiThongBao.ChoGui,
                    NgayTao = DateTimeOffset.UtcNow
                };
                db.ThongBaos.Add(notification);
                await db.SaveChangesAsync(ct);
            }
            if (notification.TrangThaiGui != TrangThaiGuiThongBao.DaGui)
                await SendWithRetryAsync(notification, user, ct);
        }
    }

    public async Task SendWithRetryAsync(ThongBao notification, NguoiDung recipient,
        CancellationToken ct)
    {
        await ScheduleNotificationRetry.RunAsync(notification, async () =>
            await sender.SendAsync(notification, recipient, ct), MaxAttempts, ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task<int[]> RecipientIdsAsync(int councilId, int topicId, CancellationToken ct)
    {
        var members = await db.ThanhVienHoiDongs.AsNoTracking().Where(x => x.MaHoiDong == councilId)
            .Select(x => x.MaGiangVien).ToListAsync(ct);
        var supervisors = await db.VaiTroGiangViens.AsNoTracking().Where(x => x.MaDeTai == topicId &&
            x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && x.NgayKetThuc == null)
            .Select(x => x.MaGiangVien).ToListAsync(ct);
        var students = await db.ThanhVienNhoms.AsNoTracking().Where(x => x.NhomSinhVien.MaDeTai == topicId &&
            x.TrangThai == TrangThaiThanhVienNhom.DaVao).Select(x => x.MaSinhVien).ToListAsync(ct);
        var leader = await db.NhomSinhViens.AsNoTracking().Where(x => x.MaDeTai == topicId)
            .Select(x => (int?)x.MaTruongNhom).ToListAsync(ct);
        return members.Concat(supervisors).Concat(students).Concat(leader.Where(x => x.HasValue)
            .Select(x => x!.Value)).Distinct().ToArray();
    }
}

public static class ScheduleNotificationRetry
{
    public static async Task RunAsync(ThongBao notification,
        Func<Task<NotificationDeliveryResult>> send, short maxAttempts,
        CancellationToken ct)
    {
        while (notification.SoLanThu < maxAttempts)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var result = await send();
                notification.SoLanThu++;
                notification.LoiGui = result.LoiGui;
                if (result.TrangThaiGui == "DaGui")
                {
                    notification.TrangThaiGui = TrangThaiGuiThongBao.DaGui;
                    notification.NgayGui = DateTimeOffset.UtcNow;
                    return;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                notification.SoLanThu++;
                notification.LoiGui = ex.Message;
            }
            notification.TrangThaiGui = TrangThaiGuiThongBao.Loi;
            if (notification.SoLanThu < maxAttempts)
                await Task.Delay(TimeSpan.FromMilliseconds(10 * notification.SoLanThu), ct);
        }
    }
}
