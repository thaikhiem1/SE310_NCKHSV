using System.Globalization;
using System.Text.Json;
using NckhManagement.Api.Models.DTOs.DuplicateChecks;
using NckhManagement.Api.Services.Registrations;

namespace NckhManagement.Api.Services.DuplicateChecks;

/// <summary>
/// Quy tắc áp ngưỡng và ghi nhận kết quả kiểm tra trùng. Thuần logic: không đụng database, kiểm thử được độc lập.
/// </summary>
public static class DuplicateCheckPolicy
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Xếp mức theo ngưỡng (so sánh "từ ngưỡng trở lên") và đóng gói kết quả trả cho người gọi.</summary>
    public static DuplicateCheckResult BuildResult(
        IReadOnlyList<DuplicateMatch> ranked, double warnThreshold, double blockThreshold,
        string? nguonDeXuat, DuplicateCheckOptions options)
    {
        var top = ranked.Count == 0 ? 0 : ranked[0].TyLe;
        var level = top >= blockThreshold ? MucTrungLap.Chan
            : top >= warnThreshold ? MucTrungLap.CanhBao
            : MucTrungLap.KhongTrung;

        var blocked = level == MucTrungLap.Chan && options.IsBlockedOnChan(nguonDeXuat);
        var matches = ranked.Where(m => m.TyLe >= warnThreshold).Take(options.MaxMatches).ToList();

        return new DuplicateCheckResult(
            level, top, warnThreshold, blockThreshold,
            ChoPhepDiTiep: !blocked,
            CanGiaiTrinh: level != MucTrungLap.KhongTrung && !blocked,
            DeTaiTrung: matches);
    }

    /// <summary>
    /// Áp kết quả lúc gửi chính thức: bị chặn thì 422; ở mức cảnh báo (hoặc Chan nhưng nguồn chỉ cảnh báo)
    /// mà thiếu giải trình thì 422. Gọi trước khi mở giao dịch ghi để không có gì phải hoàn tác.
    /// </summary>
    public static void Enforce(DuplicateCheckResult result, string? giaiTrinh)
    {
        if (!result.ChoPhepDiTiep)
        {
            throw new RegistrationProblem(422, "Đề tài trùng lặp quá mức cho phép.",
                new() { ["tenDeTai"] = [DescribeBlock(result)] });
        }

        if (result.CanGiaiTrinh && string.IsNullOrWhiteSpace(giaiTrinh))
        {
            throw new RegistrationProblem(422, "Đề tài trùng lặp với đề tài khác, cần giải trình.",
                new() { ["giaiTrinh"] = [DescribeWarning(result)] });
        }
    }

    /// <summary>
    /// Giá trị gán vào dòng phienbandetai. Giải trình chỉ được lưu khi thật sự cần (mức cảnh báo),
    /// tránh giữ lại giải trình cũ của một phiên bản đã hết trùng.
    /// </summary>
    public static VersionDuplicateColumns ToVersionColumns(
        DuplicateCheckResult result, string? giaiTrinh, int algorithmVersion)
    {
        var envelope = new DuplicateEnvelope(
            result.MucTrung, result.NguongCanhBao, result.NguongChan, algorithmVersion, result.DeTaiTrung);
        var explanation = result.CanGiaiTrinh && !string.IsNullOrWhiteSpace(giaiTrinh) ? giaiTrinh.Trim() : null;

        return new VersionDuplicateColumns(
            (decimal)SimilarityCalculator.Round(result.TyLeCaoNhat),
            JsonSerializer.Serialize(envelope, Json),
            explanation);
    }

    /// <summary>Đọc lại phong bì đã lưu; trả null nếu cột trống hoặc không đúng định dạng.</summary>
    public static DuplicateEnvelope? ReadEnvelope(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<DuplicateEnvelope>(json, Json); }
        catch (JsonException) { return null; }
    }

    private static string DescribeBlock(DuplicateCheckResult result)
    {
        var top = result.DeTaiTrung.FirstOrDefault();
        var subject = top is null ? "đề tài khác" : $"\"{top.TenDeTai}\" (đợt {top.MaDot})";
        return $"Đề tài trùng {Percent(result.TyLeCaoNhat)}% với {subject}. " +
               $"Ngưỡng chặn là {Percent(result.NguongChan)}%. Vui lòng sửa nội dung.";
    }

    private static string DescribeWarning(DuplicateCheckResult result)
    {
        var top = result.DeTaiTrung.FirstOrDefault();
        var subject = top is null ? "đề tài khác" : $"\"{top.TenDeTai}\" (đợt {top.MaDot})";
        return $"Đề tài trùng {Percent(result.TyLeCaoNhat)}% với {subject}. " +
               "Vui lòng giải trình vì sao đề tài của bạn vẫn khác.";
    }

    private static string Percent(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);
}
