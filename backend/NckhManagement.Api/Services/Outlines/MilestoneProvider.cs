using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.Outlines;

/// <summary>Mã mốc thời gian dùng trong <c>mocthoigian.loaimoc</c> (khớp RegistrationWizardValidator.Milestones).</summary>
public static class MilestoneCodes
{
    public const string RegisterTopic = "DangKyDeTai";
    public const string SubmitOutline = "NopDeCuong";
    public const string ReviewOutline = "PhanBienDeCuong";
    public const string ConfirmExecution = "XacNhanThucHien";
    public const string MidtermReport = "BaoCaoGiuaKy";
}

public interface IMilestoneProvider
{
    /// <summary>Đọc mốc của đợt từ cơ sở dữ liệu mỗi lần gọi (không lưu tạm, vì cấu hình có thể đổi giữa đợt). <c>null</c> nếu không có dòng mốc.</summary>
    Task<MilestoneInfo?> GetAsync(int periodId, string milestoneCode, CancellationToken ct);

    /// <summary>Đánh giá cửa sổ thời gian hiện tại của một bước theo quy tắc <see cref="MilestoneWindowPolicy"/>.</summary>
    Task<MilestoneWindowState> CheckAsync(int periodId, string milestoneCode, CancellationToken ct);
}

/// <summary>
/// Nơi duy nhất truy vấn mốc thời gian cho các bước của giai đoạn đề cương trở đi. Mọi nơi khác gọi qua đây
/// để sau này đổi ý nghĩa "không bắt buộc" hay "không có mốc" chỉ phải sửa một chỗ.
/// </summary>
public sealed class MilestoneProvider(AppDbContext db, TimeProvider clock) : IMilestoneProvider
{
    public async Task<MilestoneInfo?> GetAsync(int periodId, string milestoneCode, CancellationToken ct) =>
        await db.MocThoiGians.AsNoTracking()
            .Where(x => x.MaDot == periodId && x.LoaiMoc == milestoneCode)
            .Select(x => new MilestoneInfo(x.ThoiGianBatDau, x.HanChot, x.BatBuoc))
            .FirstOrDefaultAsync(ct);

    public async Task<MilestoneWindowState> CheckAsync(int periodId, string milestoneCode, CancellationToken ct)
    {
        var period = await db.DotDangKys.AsNoTracking()
            .Where(x => x.MaDot == periodId)
            .Select(x => new { x.TrangThai, x.DaXoa, x.NgayBatDau, x.NgayKetThuc })
            .FirstOrDefaultAsync(ct);
        if (period is null || period.DaXoa || period.TrangThai != TrangThaiDotDangKy.DaKichHoat)
            return MilestoneWindowState.OutsidePeriod;

        var milestone = await GetAsync(periodId, milestoneCode, ct);
        return MilestoneWindowPolicy.Evaluate(clock.GetUtcNow(), period.NgayBatDau, period.NgayKetThuc, milestone);
    }
}
