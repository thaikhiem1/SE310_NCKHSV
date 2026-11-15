using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Topics;

/// <summary>Quy tắc cửa sổ đăng đề tài; thuần logic để kiểm thử không cần database.</summary>
public static class TopicWindowPolicy
{
    /// <summary>
    /// Đợt phải kích hoạt, chưa xóa, và <paramref name="now"/> nằm trong cửa sổ.
    /// Nếu có mốc DangKyDeTai thì dùng [ThoiGianBatDau ?? NgayBatDau, HanChot]; không thì dùng [NgayBatDau, NgayKetThuc] của đợt.
    /// </summary>
    public static bool IsOpen(
        TrangThaiDotDangKy status, bool deleted, DateTimeOffset periodStart, DateTimeOffset periodEnd,
        DateTimeOffset? milestoneStart, DateTimeOffset? milestoneDeadline, bool hasMilestone, DateTimeOffset now)
    {
        if (deleted || status != TrangThaiDotDangKy.DaKichHoat) return false;
        if (hasMilestone)
        {
            var from = milestoneStart ?? periodStart;
            return now >= from && now <= (milestoneDeadline ?? periodEnd);
        }
        return now >= periodStart && now <= periodEnd;
    }
}
