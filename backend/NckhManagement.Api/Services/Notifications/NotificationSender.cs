using NckhManagement.Api.Models.DTOs.Notifications;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Notifications;

// Email và Zalo chỉ mô phỏng. Kết quả DaGui nghĩa là mock đã tiếp nhận, không phải gửi thật.
public sealed class NotificationSender(ILogger<NotificationSender> logger)
{
    public Task<NotificationDeliveryResult> SendAsync(ThongBao notification, NguoiDung recipient,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (notification.KenhGui == KenhGuiThongBao.Email && string.IsNullOrWhiteSpace(recipient.Email))
            return Task.FromResult(new NotificationDeliveryResult("Loi", "Người nhận chưa có email."));
        logger.LogInformation("Notification {Id}: {Channel} adapter accepted recipient {UserId}",
            notification.MaThongBao, notification.KenhGui, recipient.MaNguoiDung);
        return Task.FromResult(new NotificationDeliveryResult("DaGui", null));
    }
}
