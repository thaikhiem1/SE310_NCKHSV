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
    public const string FinalReport = "BaoCaoCuoiKy";
    public const string GradeSupervisor = "ChamGVHD";
    public const string GradeReviewer = "ChamGVPB";
}

/// <summary>
/// Gia hạn mốc cho từng đề tài: Khoa duyệt ghi một dòng <c>yeucau</c> (đã duyệt, có <c>hanmoi</c>) với loại yêu cầu dưới đây.
/// Hạn hiệu lực của đề tài là hạn lớn hơn giữa hạn của đợt và hạn đã gia hạn.
/// </summary>
public static class MilestoneExtensions
{
    public const string FinalReport = "GiaHanBaoCaoCuoiKy";
    public const string GradeSupervisor = "GiaHanChamGVHD";
    public const string GradeReviewer = "GiaHanChamGVPB";

    public static readonly string[] AllTypes = [FinalReport, GradeSupervisor, GradeReviewer];

    /// <summary>Loại yêu cầu gia hạn của một mốc; <c>null</c> nếu mốc đó không gia hạn được theo đề tài.</summary>
    public static string? RequestTypeFor(string milestoneCode) => milestoneCode switch
    {
        MilestoneCodes.FinalReport => FinalReport,
        MilestoneCodes.GradeSupervisor => GradeSupervisor,
        MilestoneCodes.GradeReviewer => GradeReviewer,
        _ => null
    };

    public static string? MilestoneFor(string requestType) => requestType switch
    {
        FinalReport => MilestoneCodes.FinalReport,
        GradeSupervisor => MilestoneCodes.GradeSupervisor,
        GradeReviewer => MilestoneCodes.GradeReviewer,
        _ => null
    };

    /// <summary>Hạn mới chỉ hợp lệ khi muộn hơn hạn hiện tại và không vượt ngày kết thúc của đợt.</summary>
    public static bool IsValidExtension(DateTimeOffset current, DateTimeOffset requested, DateTimeOffset now, DateTimeOffset periodEnd) =>
        requested > current && requested > now && requested <= periodEnd;
}

public interface IMilestoneProvider
{
    /// <summary>Đọc mốc của đợt từ cơ sở dữ liệu mỗi lần gọi (không lưu tạm, vì cấu hình có thể đổi giữa đợt). <c>null</c> nếu không có dòng mốc.</summary>
    Task<MilestoneInfo?> GetAsync(int periodId, string milestoneCode, CancellationToken ct);

    /// <summary>Trạng thái cửa sổ của mốc so với giờ hiện tại, kèm điều kiện đợt đang hoạt động.</summary>
    Task<MilestoneWindowState> CheckAsync(int periodId, string milestoneCode, CancellationToken ct);

    /// <summary>Như <see cref="GetAsync"/> nhưng hạn chót tính cả gia hạn đã duyệt cho đề tài.</summary>
    Task<MilestoneInfo?> GetForTopicAsync(int periodId, string milestoneCode, int topicId, CancellationToken ct);

    /// <summary>Như <see cref="CheckAsync"/> nhưng tính cả gia hạn đã duyệt cho đề tài.</summary>
    Task<MilestoneWindowState> CheckForTopicAsync(int periodId, string milestoneCode, int topicId, CancellationToken ct);
}

public sealed class MilestoneProvider(AppDbContext db, TimeProvider clock) : IMilestoneProvider
{
    public async Task<MilestoneInfo?> GetAsync(int periodId, string milestoneCode, CancellationToken ct) =>
        await db.MocThoiGians.AsNoTracking()
            .Where(x => x.MaDot == periodId && x.LoaiMoc == milestoneCode)
            .Select(x => new MilestoneInfo(x.ThoiGianBatDau, x.HanChot, x.BatBuoc))
            .FirstOrDefaultAsync(ct);

    public async Task<MilestoneInfo?> GetForTopicAsync(int periodId, string milestoneCode, int topicId, CancellationToken ct)
    {
        var info = await GetAsync(periodId, milestoneCode, ct);
        if (info is null || MilestoneExtensions.RequestTypeFor(milestoneCode) is not { } type) return info;
        var extended = await db.YeuCaus.AsNoTracking()
            .Where(y => y.MaDeTai == topicId && y.LoaiYeuCau == type && y.TrangThai == TrangThaiYeuCau.DaDuyet && y.HanMoi != null)
            .Select(y => y.HanMoi).MaxAsync(ct);
        return extended is { } deadline && deadline > info.Deadline ? info with { Deadline = deadline } : info;
    }

    public Task<MilestoneWindowState> CheckAsync(int periodId, string milestoneCode, CancellationToken ct) =>
        CheckCoreAsync(periodId, milestoneCode, null, ct);

    public Task<MilestoneWindowState> CheckForTopicAsync(int periodId, string milestoneCode, int topicId, CancellationToken ct) =>
        CheckCoreAsync(periodId, milestoneCode, topicId, ct);

    private async Task<MilestoneWindowState> CheckCoreAsync(int periodId, string milestoneCode, int? topicId, CancellationToken ct)
    {
        var period = await db.DotDangKys.AsNoTracking()
            .Where(x => x.MaDot == periodId)
            .Select(x => new { x.TrangThai, x.DaXoa, x.NgayBatDau, x.NgayKetThuc })
            .FirstOrDefaultAsync(ct);
        if (period is null || period.DaXoa || period.TrangThai != TrangThaiDotDangKy.DaKichHoat)
            return MilestoneWindowState.OutsidePeriod;
        var milestone = topicId is { } id
            ? await GetForTopicAsync(periodId, milestoneCode, id, ct)
            : await GetAsync(periodId, milestoneCode, ct);
        return MilestoneWindowPolicy.Evaluate(clock.GetUtcNow(), period.NgayBatDau, period.NgayKetThuc, milestone);
    }
}
