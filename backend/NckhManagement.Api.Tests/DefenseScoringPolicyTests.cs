using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.DefenseResults;
using Xunit;

namespace NckhManagement.Api.Tests;

public class DefenseScoringPolicyTests
{
    private static readonly IReadOnlyList<RubricCriterionRule> StandardRubric =
    [
        new(1, 1, "Báo cáo", 40m, 4.0m),
        new(2, 2, "Source code", 30m, 4.0m),
        new(3, 3, "Thuyết trình", 30m, null)
    ];

    private const string StandardGradeBands =
        """[{"ten":"Không đạt","tu":0,"den":5},{"ten":"Đạt","tu":5,"den":7},{"ten":"Khá","tu":7,"den":8.5},{"ten":"Giỏi","tu":8.5,"den":9.5},{"ten":"Xuất sắc","tu":9.5,"den":10}]""";

    [Fact]
    public void CanOpenCouncilScoring_RequiresOfficialSchedule_NotFinalized_AndAtOrAfterStartTime()
    {
        var start = new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.FromHours(7));

        Assert.False(DefenseScoringPolicy.CanOpenCouncilScoring("DuKien", start, null, start.AddMinutes(5)));
        Assert.False(DefenseScoringPolicy.CanOpenCouncilScoring("ChinhThuc", start, null, start.AddMinutes(-1)));
        Assert.True(DefenseScoringPolicy.CanOpenCouncilScoring("ChinhThuc", start, null, start));
        Assert.False(DefenseScoringPolicy.CanOpenCouncilScoring("ChinhThuc", start, start.AddHours(1), start.AddMinutes(30)));
    }

    [Fact]
    public void EvaluateRubricScores_ComputesWeightedScore_AndFlagsFailingScore()
    {
        var passInputs = new List<RubricScoreValue>
        {
            new(1, 8.5m, "Tốt"),
            new(2, 8.0m, "Rõ ràng"),
            new(3, 9.0m, "Tự tin")
        };

        var passResult = DefenseScoringPolicy.EvaluateRubricScores(StandardRubric, passInputs);
        Assert.True(passResult.IsValid);
        Assert.Equal(8.50m, passResult.WeightedScore);
        Assert.False(passResult.HasFailingScore);

        var failInputs = new List<RubricScoreValue>
        {
            new(1, 7.0m, null),
            new(2, 3.5m, "Thiếu kiểm thử"),
            new(3, 8.0m, null)
        };

        var failResult = DefenseScoringPolicy.EvaluateRubricScores(StandardRubric, failInputs);
        Assert.True(failResult.IsValid);
        Assert.True(failResult.HasFailingScore);
        Assert.Single(failResult.FailedCriteriaNames);
        Assert.Contains("Source code", failResult.FailedCriteriaNames[0]);
    }

    [Fact]
    public void EvaluateRubricScores_RejectsOutOfRangeOrMissingCriteria()
    {
        var missing = DefenseScoringPolicy.EvaluateRubricScores(StandardRubric, [new(1, 8m, null)]);
        Assert.False(missing.IsValid);

        var outOfRange = DefenseScoringPolicy.EvaluateRubricScores(StandardRubric,
            [new(1, 10.5m, null), new(2, 8m, null), new(3, 8m, null)]);
        Assert.False(outOfRange.IsValid);
    }

    [Fact]
    public void ValidateCouncilScoring_BlocksWhenMissingChairSecretaryOrMinimum_AndWarnsOnDiscrepancy()
    {
        var incomplete = DefenseScoringPolicy.ValidateCouncilScoring(
            [
                new(1, "Nguyễn A", LoaiVaiTroHoiDong.ChuTich, 8.5m, false),
                new(2, "Trần B", LoaiVaiTroHoiDong.ThuKy, null, false),
                new(3, "Lê C", LoaiVaiTroHoiDong.UyVien, 8.0m, false)
            ],
            minimumMembers: 3,
            discrepancyThreshold: 2.0m);

        Assert.False(incomplete.CanFinalize);
        Assert.True(incomplete.ChairScored);
        Assert.False(incomplete.SecretaryScored);
        Assert.Single(incomplete.MissingMembers);

        var discrepant = DefenseScoringPolicy.ValidateCouncilScoring(
            [
                new(1, "Nguyễn A", LoaiVaiTroHoiDong.ChuTich, 9.0m, false),
                new(2, "Trần B", LoaiVaiTroHoiDong.ThuKy, 6.5m, false),
                new(3, "Lê C", LoaiVaiTroHoiDong.UyVien, 8.0m, false)
            ],
            minimumMembers: 3,
            discrepancyThreshold: 2.0m);

        Assert.True(discrepant.CanFinalize);
        Assert.Equal(2.50m, discrepant.Discrepancy);
        Assert.True(discrepant.HasDiscrepancyWarning);
    }

    [Fact]
    public void ComputeFinalScore_AggregatesWeightedTotal_BlocksMissingSource_AndRespectsCouncilFail()
    {
        var missing = DefenseScoringPolicy.ComputeFinalScore(
            8.0m, null, 8.5m, 30m, 30m, 40m, 5.0m, KetLuanBaoVe.Dat, StandardGradeBands);
        Assert.False(missing.IsComplete);
        Assert.Contains("Điểm GVPB", missing.MissingSources);

        var pass = DefenseScoringPolicy.ComputeFinalScore(
            8.0m, 8.5m, 9.0m, 30m, 30m, 40m, 5.0m, KetLuanBaoVe.Dat, StandardGradeBands);
        Assert.True(pass.IsComplete);
        Assert.Equal(8.55m, pass.DiemTong);
        Assert.Equal("Giỏi", pass.XepLoai);
        Assert.Equal("Dat", pass.KetQuaCuoi);

        // Điểm tổng >= 5 nhưng Hội đồng kết luận Không đạt => Kết quả cuối là Không đạt
        var councilFail = DefenseScoringPolicy.ComputeFinalScore(
            7.0m, 7.0m, 6.0m, 30m, 30m, 40m, 5.0m, KetLuanBaoVe.KhongDat, StandardGradeBands);
        Assert.True(councilFail.IsComplete);
        Assert.Equal("KhongDat", councilFail.KetQuaCuoi);
        Assert.Equal("Không đạt", councilFail.XepLoai);
    }

    [Fact]
    public void RetakeAndAppealRules_EnforcePublishedDeadlineAndAttemptLimits()
    {
        var now = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(7));
        var publishedAt = now.AddDays(-1);
        var deadline = now.AddDays(5);

        Assert.True(DefenseScoringPolicy.CanRequestRetake("DaCongBo", publishedAt, "KhongDat", 1, 1, false));
        Assert.False(DefenseScoringPolicy.CanRequestRetake("DaCongBo", publishedAt, "KhongDat", 2, 1, false));
        Assert.False(DefenseScoringPolicy.CanRequestRetake("DaCongBo", publishedAt, "KhongDat", 1, 1, true));
        Assert.False(DefenseScoringPolicy.CanRequestRetake("DaTinh", null, "KhongDat", 1, 1, false));

        Assert.True(DefenseScoringPolicy.CanSubmitAppeal("DaCongBo", publishedAt, deadline, now, false));
        Assert.True(DefenseScoringPolicy.CanSubmitAppeal("DaDieuChinh", publishedAt, deadline, now, false));
        Assert.False(DefenseScoringPolicy.CanSubmitAppeal("DaTinh", null, deadline, now, false));
        Assert.False(DefenseScoringPolicy.CanSubmitAppeal("DaCongBo", publishedAt, now.AddMinutes(-5), now, false));
        Assert.False(DefenseScoringPolicy.CanSubmitAppeal("DaCongBo", publishedAt, deadline, now, true));

        Assert.True(DefenseScoringPolicy.CanSubmitAppeal("DaCongBoKetQua", "DaCongBo", publishedAt, deadline, now, false));
        Assert.True(DefenseScoringPolicy.CanSubmitAppeal("ChoChinhSuaSauBaoVe", "DaCongBo", publishedAt, deadline, now, false));
        Assert.False(DefenseScoringPolicy.CanSubmitAppeal("DuDieuKienBaoVe", "DaCongBo", publishedAt, deadline, now, false));
        Assert.False(DefenseScoringPolicy.CanSubmitAppeal("DaXepLichBaoVe", "DaCongBo", publishedAt, deadline, now, false));
        Assert.False(DefenseScoringPolicy.CanSubmitAppeal("KhongDatNghiemThu", "DaCongBo", publishedAt, deadline, now, false));
    }

    [Fact]
    public void ResolveGrade_HandlesUpperBoundExactTen_AndPrecisionValidation()
    {
        Assert.Equal("Xuất sắc", DefenseScoringPolicy.ResolveGrade(10.0m, "Dat", StandardGradeBands));
        Assert.Equal("Đạt", DefenseScoringPolicy.ResolveGrade(5.0m, "Dat", StandardGradeBands));
        Assert.Equal("Không đạt", DefenseScoringPolicy.ResolveGrade(9.8m, "KhongDat", StandardGradeBands));

        Assert.True(DefenseScoringPolicy.IsScoreInRange(8.75m));
        Assert.False(DefenseScoringPolicy.IsScoreInRange(8.125m));
        Assert.False(DefenseScoringPolicy.IsScoreInRange(-0.5m));
        Assert.False(DefenseScoringPolicy.IsScoreInRange(10.01m));
    }
}
