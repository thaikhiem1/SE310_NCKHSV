using System.Text.Json;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.DefenseResults;

public sealed record RubricCriterionRule(
    int MaTieuChi,
    int ThuTu,
    string TenTieuChi,
    decimal TrongSo,
    decimal? NguongDiemLiet);

public sealed record RubricScoreValue(
    int MaTieuChi,
    decimal Diem,
    string? NhanXet);

public sealed record RubricEvaluationResult(
    bool IsValid,
    string? Error,
    decimal WeightedScore,
    bool HasFailingScore,
    IReadOnlyList<string> FailedCriteriaNames);

public sealed record CouncilMemberScoreState(
    int MaGiangVien,
    string HoTen,
    LoaiVaiTroHoiDong VaiTro,
    decimal? DiemSo,
    bool DiemLiet);

public sealed record CouncilValidationResult(
    bool CanFinalize,
    bool ChairScored,
    bool SecretaryScored,
    int ScoredCount,
    int RequiredMinimum,
    decimal? MinScore,
    decimal? MaxScore,
    decimal? Discrepancy,
    decimal DiscrepancyThreshold,
    bool HasDiscrepancyWarning,
    bool HasFailingScore,
    IReadOnlyList<string> MissingMembers,
    IReadOnlyList<string> BlockingReasons);

public sealed record GradeBandRule(string Ten, decimal Tu, decimal Den);

public sealed record FinalScoreCalculationResult(
    bool IsComplete,
    IReadOnlyList<string> MissingSources,
    decimal? DiemTong,
    string? XepLoai,
    string? KetQuaCuoi);

/// <summary>
/// Luật nghiệp vụ thuần cho phân hệ Bảo vệ, Chấm điểm &amp; Kết quả (UC-34..UC-40).
/// Không phụ thuộc EF Core để kiểm thử đơn vị độc lập.
/// </summary>
public static class DefenseScoringPolicy
{
    public const string ScoreSupervisor = "DiemGVHD";
    public const string ScoreReviewer = "DiemGVPB";
    public const string ScoreCouncil = "DiemHoiDong";

    public const string ScheduleDraft = "DuKien";
    public const string ScheduleOfficial = "ChinhThuc";
    public const string ScheduleDefended = "DaBaoVe";
    public const string ScheduleCancelled = "DaHuy";

    public const string SummaryDraft = "Nhap";
    public const string SummaryCalculated = "DaTinh";
    public const string SummaryPublished = "DaCongBo";
    public const string SummaryAdjusted = "DaDieuChinh";

    public const string FinalPass = "Dat";
    public const string FinalFail = "KhongDat";

    public const string AppealPending = "ChoXuLy";
    public const string AppealAssigned = "DangXemXet";
    public const string AppealResponded = "DaPhanHoi";
    public const string AppealResolved = "DaXuLy";

    public const string AppealKeep = "GiuNguyen";
    public const string AppealAdjust = "DieuChinh";

    public const string DocDefenseMinutes = "BienBanBaoVe";
    public const string DocPostDefenseEdit = "BanChinhSuaSauBaoVe";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    public static bool IsScoreInRange(decimal value) => value is >= 0m and <= 10m && HasAtMostTwoDecimals(value);

    public static bool CanOpenCouncilScoring(
        string? scheduleStatus,
        DateTimeOffset startTime,
        DateTimeOffset? finalizedAt,
        DateTimeOffset now) =>
        string.Equals(scheduleStatus, ScheduleOfficial, StringComparison.OrdinalIgnoreCase)
        && finalizedAt is null
        && now >= startTime;

    public static RubricEvaluationResult EvaluateRubricScores(
        IReadOnlyList<RubricCriterionRule> rubric,
        IReadOnlyList<RubricScoreValue>? inputs)
    {
        if (rubric.Count == 0)
            return new(false, "Đợt nghiên cứu chưa cấu hình tiêu chí Rubric.", 0m, false, Array.Empty<string>());

        if (inputs is null || inputs.Count == 0)
            return new(false, "Vui lòng nhập điểm cho tất cả tiêu chí Rubric.", 0m, false, Array.Empty<string>());

        var weightSum = rubric.Sum(r => r.TrongSo);
        if (weightSum <= 0m)
            return new(false, "Tổng trọng số Rubric của đợt không hợp lệ.", 0m, false, Array.Empty<string>());

        var inputMap = new Dictionary<int, RubricScoreValue>();
        foreach (var item in inputs)
        {
            if (!inputMap.TryAdd(item.MaTieuChi, item))
                return new(false, "Danh sách điểm Rubric có tiêu chí bị trùng.", 0m, false, Array.Empty<string>());
            if (!IsScoreInRange(item.Diem))
                return new(false, "Điểm từng tiêu chí phải nằm trong khoảng 0–10 (tối đa 2 chữ số thập phân).", 0m, false, Array.Empty<string>());
        }

        if (inputMap.Count != rubric.Count || rubric.Any(r => !inputMap.ContainsKey(r.MaTieuChi)))
            return new(false, "Cần nhập đầy đủ điểm cho toàn bộ tiêu chí Rubric của đợt.", 0m, false, Array.Empty<string>());

        decimal weighted = 0m;
        var failedCriteria = new List<string>();
        foreach (var criterion in rubric.OrderBy(r => r.ThuTu))
        {
            var entry = inputMap[criterion.MaTieuChi];
            weighted += entry.Diem * criterion.TrongSo / weightSum;
            if (criterion.NguongDiemLiet.HasValue && entry.Diem < criterion.NguongDiemLiet.Value)
                failedCriteria.Add($"{criterion.TenTieuChi} ({entry.Diem:0.##} < {criterion.NguongDiemLiet.Value:0.##})");
        }

        var rounded = decimal.Round(weighted, 2, MidpointRounding.AwayFromZero);
        return new(true, null, rounded, failedCriteria.Count > 0, failedCriteria);
    }

    public static CouncilValidationResult ValidateCouncilScoring(
        IReadOnlyList<CouncilMemberScoreState> members,
        int minimumMembers,
        decimal discrepancyThreshold)
    {
        var requiredMin = Math.Max(3, minimumMembers);
        var scored = members.Where(m => m.DiemSo.HasValue).ToList();
        var missing = members.Where(m => !m.DiemSo.HasValue).Select(m => $"{m.HoTen} ({FormatRole(m.VaiTro)})").ToList();
        var chairScored = members.Any(m => m.VaiTro == LoaiVaiTroHoiDong.ChuTich && m.DiemSo.HasValue);
        var secretaryScored = members.Any(m => m.VaiTro == LoaiVaiTroHoiDong.ThuKy && m.DiemSo.HasValue);

        var blocking = new List<string>();
        if (!chairScored) blocking.Add("Chủ tịch Hội đồng chưa nhập điểm.");
        if (!secretaryScored) blocking.Add("Thư ký Hội đồng chưa nhập điểm.");
        if (scored.Count < requiredMin)
            blocking.Add($"Chưa đủ số thành viên Hội đồng tối thiểu đã chấm ({scored.Count}/{requiredMin}).");

        decimal? minScore = scored.Count > 0 ? scored.Min(m => m.DiemSo!.Value) : null;
        decimal? maxScore = scored.Count > 0 ? scored.Max(m => m.DiemSo!.Value) : null;
        decimal? discrepancy = minScore.HasValue && maxScore.HasValue
            ? decimal.Round(maxScore.Value - minScore.Value, 2, MidpointRounding.AwayFromZero)
            : null;
        var hasDiscrepancyWarning = discrepancy.HasValue && discrepancy.Value > discrepancyThreshold;
        var hasFailingScore = scored.Any(m => m.DiemLiet);

        return new(
            CanFinalize: blocking.Count == 0,
            ChairScored: chairScored,
            SecretaryScored: secretaryScored,
            ScoredCount: scored.Count,
            RequiredMinimum: requiredMin,
            MinScore: minScore,
            MaxScore: maxScore,
            Discrepancy: discrepancy,
            DiscrepancyThreshold: discrepancyThreshold,
            HasDiscrepancyWarning: hasDiscrepancyWarning,
            HasFailingScore: hasFailingScore,
            MissingMembers: missing,
            BlockingReasons: blocking);
    }

    public static decimal ComputeCouncilAverage(IReadOnlyList<decimal> scores)
    {
        if (scores.Count == 0)
            throw new ArgumentException("Danh sách điểm Hội đồng không được rỗng.", nameof(scores));
        return decimal.Round(scores.Average(), 2, MidpointRounding.AwayFromZero);
    }

    public static FinalScoreCalculationResult ComputeFinalScore(
        decimal? diemGvhd,
        decimal? diemGvpb,
        decimal? diemHoiDong,
        decimal trongSoGvhd,
        decimal trongSoGvpb,
        decimal trongSoHoiDong,
        decimal diemDat,
        KetLuanBaoVe? ketLuanHd,
        string? thangXepLoaiJson)
    {
        var missing = new List<string>();
        if (!diemGvhd.HasValue) missing.Add("Điểm GVHD");
        if (!diemGvpb.HasValue) missing.Add("Điểm GVPB");
        if (!diemHoiDong.HasValue) missing.Add("Điểm Hội đồng");
        if (missing.Count > 0)
            return new(false, missing, null, null, null);

        var weightSum = trongSoGvhd + trongSoGvpb + trongSoHoiDong;
        if (weightSum <= 0m)
            return new(false, new[] { "Trọng số chấm điểm không hợp lệ" }, null, null, null);

        var total = decimal.Round(
            (diemGvhd!.Value * trongSoGvhd + diemGvpb!.Value * trongSoGvpb + diemHoiDong!.Value * trongSoHoiDong) / weightSum,
            2,
            MidpointRounding.AwayFromZero);

        var isFail = total < diemDat || ketLuanHd == KetLuanBaoVe.KhongDat;
        var finalResult = isFail ? FinalFail : FinalPass;
        var grade = ResolveGrade(total, finalResult, thangXepLoaiJson);

        return new(true, Array.Empty<string>(), total, grade, finalResult);
    }

    public static string ResolveGrade(decimal totalScore, string finalResult, string? thangXepLoaiJson)
    {
        if (string.Equals(finalResult, FinalFail, StringComparison.OrdinalIgnoreCase))
            return "Không đạt";

        var bands = ParseGradeBands(thangXepLoaiJson);
        if (bands.Count == 0)
            return totalScore switch
            {
                >= 9.0m => "Xuất sắc",
                >= 8.0m => "Giỏi",
                >= 7.0m => "Khá",
                >= 5.0m => "Đạt",
                _ => "Không đạt"
            };

        var ordered = bands.OrderBy(b => b.Tu).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var band = ordered[i];
            var isLast = i == ordered.Count - 1;
            var matches = isLast
                ? totalScore >= band.Tu && totalScore <= band.Den
                : totalScore >= band.Tu && totalScore < band.Den;
            if (matches) return band.Ten.Trim();
        }

        return ordered[^1].Ten.Trim();
    }

    public static IReadOnlyList<GradeBandRule> ParseGradeBands(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<GradeBandRule>();
        try
        {
            return JsonSerializer.Deserialize<List<GradeBandRule>>(json, JsonOptions)?
                .Where(b => b is not null && !string.IsNullOrWhiteSpace(b.Ten))
                .OrderBy(b => b.Tu)
                .ToList() ?? new List<GradeBandRule>();
        }
        catch (JsonException)
        {
            return Array.Empty<GradeBandRule>();
        }
    }

    public static bool IsPublishedForStudent(string? summaryStatus, DateTimeOffset? publishedAt) =>
        publishedAt.HasValue && (summaryStatus is SummaryPublished or SummaryAdjusted);

    public static bool CanRequestRetake(
        string? summaryStatus,
        DateTimeOffset? publishedAt,
        string? finalResult,
        int attemptNumber,
        int maxRetakes,
        bool hasPendingAppeal) =>
        IsPublishedForStudent(summaryStatus, publishedAt)
        && string.Equals(finalResult, FinalFail, StringComparison.OrdinalIgnoreCase)
        && !hasPendingAppeal
        && attemptNumber < 1 + Math.Max(0, maxRetakes);

    public static bool IsTopicEligibleForAppeal(string? topicStatus) =>
        topicStatus is TrangThaiDeTai.DaCongBoKetQua or TrangThaiDeTai.ChoChinhSuaSauBaoVe;

    public static bool CanSubmitAppeal(
        string? summaryStatus,
        DateTimeOffset? publishedAt,
        DateTimeOffset? appealDeadline,
        DateTimeOffset now,
        bool hasActiveAppeal) =>
        IsPublishedForStudent(summaryStatus, publishedAt)
        && appealDeadline.HasValue
        && now <= appealDeadline.Value
        && !hasActiveAppeal;

    public static bool CanSubmitAppeal(
        string? topicStatus,
        string? summaryStatus,
        DateTimeOffset? publishedAt,
        DateTimeOffset? appealDeadline,
        DateTimeOffset now,
        bool hasActiveAppeal) =>
        IsTopicEligibleForAppeal(topicStatus)
        && CanSubmitAppeal(summaryStatus, publishedAt, appealDeadline, now, hasActiveAppeal);

    public static string FormatRole(LoaiVaiTroHoiDong role) => role switch
    {
        LoaiVaiTroHoiDong.ChuTich => "Chủ tịch",
        LoaiVaiTroHoiDong.ThuKy => "Thư ký",
        LoaiVaiTroHoiDong.UyVien => "Ủy viên",
        _ => role.ToString()
    };

    public static string FormatConclusion(KetLuanBaoVe? conclusion) => conclusion switch
    {
        KetLuanBaoVe.Dat => "Đạt",
        KetLuanBaoVe.DatCoChinhSua => "Đạt có chỉnh sửa",
        KetLuanBaoVe.KhongDat => "Không đạt",
        _ => "Chưa có kết luận"
    };
}
