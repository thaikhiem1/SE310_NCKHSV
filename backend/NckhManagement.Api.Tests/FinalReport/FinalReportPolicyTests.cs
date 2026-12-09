using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.FinalReport;
using NckhManagement.Api.Services.Outlines;
using Xunit;

namespace NckhManagement.Api.Tests.FinalReport;

public sealed class FinalReportPolicyTests
{
    private static readonly byte[] Pdf = "%PDF-1.7"u8.ToArray();
    private static readonly byte[] Zip = [0x50, 0x4B, 0x03, 0x04, 0, 0, 0, 0];

    // ----- Trạng thái báo cáo -----

    [Theory]
    [InlineData(false, false, null, "ChuaNop")]
    [InlineData(true, false, null, "ChoGVHDDuyet")]
    [InlineData(true, true, "Duyet", "DaDuyet")]
    [InlineData(true, true, "YeuCauSua", "CanSua")]
    public void ReportStatusFollowsTheLatestSubmissionAndReview(bool submitted, bool reviewed, string? result, string expected) =>
        Assert.Equal(expected, FinalReportPolicy.ReportStatus(submitted, reviewed, result));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(-3, 1)]
    public void SubmissionsAllowedIsOnePlusResubmissions(int resubmissions, int expected) =>
        Assert.Equal(expected, FinalReportPolicy.MaxSubmissions(resubmissions));

    // ----- Nộp báo cáo -----

    [Fact]
    public void FirstSubmissionIsAllowedWhileExecuting() =>
        Assert.True(FinalReportPolicy.CanSubmit("DangThucHien", false, "ChuaNop", 0, 1).Allowed);

    [Fact]
    public void ReturnedReportCanBeResubmittedWhileAttemptsRemain()
    {
        Assert.True(FinalReportPolicy.CanSubmit("DangThucHien", false, "CanSua", 1, 1).Allowed);
        var exhausted = FinalReportPolicy.CanSubmit("DangThucHien", false, "CanSua", 2, 1);
        Assert.False(exhausted.Allowed);
        Assert.Contains("hết 2 lần", exhausted.Error);
    }

    [Theory]
    [InlineData("ChoGVHDDuyetBaoCaoCuoiKy", "ChoGVHDDuyet")]
    [InlineData("ChoChamBaoCaoCuoiKy", "DaDuyet")]
    [InlineData("DuDieuKienBaoVe", "DaDuyet")]
    [InlineData("ChoXacNhanThucHien", "ChuaNop")]
    [InlineData("KhongDuDieuKienBaoVe", "ChuaNop")]
    public void SubmissionIsBlockedOutsideTheExecutionStage(string topicStatus, string reportStatus) =>
        Assert.False(FinalReportPolicy.CanSubmit(topicStatus, false, reportStatus, 0, 3).Allowed);

    [Fact]
    public void CancelledTopicCannotSubmit() =>
        Assert.False(FinalReportPolicy.CanSubmit("DangThucHien", true, "ChuaNop", 0, 1).Allowed);

    // ----- GVHD duyệt -----

    [Fact]
    public void OnlyAPendingReportOfAWaitingTopicCanBeReviewed()
    {
        Assert.True(FinalReportPolicy.CanReview("ChoGVHDDuyetBaoCaoCuoiKy", false, "ChoGVHDDuyet").Allowed);
        Assert.False(FinalReportPolicy.CanReview("DangThucHien", false, "ChoGVHDDuyet").Allowed);
        Assert.False(FinalReportPolicy.CanReview("ChoGVHDDuyetBaoCaoCuoiKy", false, "DaDuyet").Allowed);
        Assert.False(FinalReportPolicy.CanReview("ChoGVHDDuyetBaoCaoCuoiKy", true, "ChoGVHDDuyet").Allowed);
    }

    [Fact]
    public void RevisionNeedsAnotherAttemptRemaining()
    {
        Assert.True(FinalReportPolicy.CanRequestRevision(1, 1).Allowed);
        Assert.False(FinalReportPolicy.CanRequestRevision(2, 1).Allowed);
        Assert.False(FinalReportPolicy.CanRequestRevision(1, 0).Allowed);
    }

    [Fact]
    public void ReviewOutcomesMoveTheTopic()
    {
        Assert.Equal("ChoChamBaoCaoCuoiKy", FinalReportPolicy.TopicStatusAfterReview("Duyet"));
        Assert.Equal("DangThucHien", FinalReportPolicy.TopicStatusAfterReview("YeuCauSua"));
        Assert.Equal("ChoGVHDDuyetBaoCaoCuoiKy", FinalReportPolicy.TopicStatusAfterSubmit());
        Assert.True(FinalReportPolicy.ReviewNeedsComment("YeuCauSua"));
        Assert.False(FinalReportPolicy.ReviewNeedsComment("Duyet"));
        Assert.True(FinalReportPolicy.IsValidResult("Duyet"));
        Assert.False(FinalReportPolicy.IsValidResult("Dat"));
    }

    // ----- Source code -----

    [Theory]
    [InlineData(true, 0, null, true)]
    [InlineData(false, 2, "commit abc123", true)]
    [InlineData(false, 0, null, false)]
    [InlineData(true, 1, "commit abc123", false)]
    [InlineData(false, 1, null, false)]
    [InlineData(false, 1, "   ", false)]
    [InlineData(false, 6, "commit abc123", false)]
    public void SourceCodeIsRequiredAsExactlyOneOfZipOrLinks(bool zip, int links, string? note, bool expected) =>
        Assert.Equal(expected, FinalReportPolicy.ValidateSourceChoice(zip, links, note).Allowed);

    [Fact]
    public void LinkSnapshotHasALengthLimit() =>
        Assert.False(FinalReportPolicy.ValidateSourceChoice(false, 1, new string('x', 1001)).Allowed);

    // ----- Tài liệu dự án -----

    [Theory]
    [InlineData("DangThucHien", false, true)]
    [InlineData("ChoGVHDDuyetBaoCaoCuoiKy", false, false)]
    [InlineData("ChoChamBaoCaoCuoiKy", false, false)]
    [InlineData("DangThucHien", true, false)]
    public void ProjectDocumentsAreUploadedOnlyWhileExecuting(string status, bool cancelled, bool expected) =>
        Assert.Equal(expected, FinalReportPolicy.CanUploadProjectDocument(status, cancelled).Allowed);

    [Fact]
    public void ProjectFilesAreCheckedByExtensionSizeAndContent()
    {
        Assert.True(FinalReportPolicy.ValidateProjectFile("so-do.pdf", 1000, Pdf, out _));
        Assert.True(FinalReportPolicy.ValidateProjectFile("data.ZIP", 1000, Zip, out _));
        Assert.False(FinalReportPolicy.ValidateProjectFile("run.exe", 1000, Pdf, out var ext));
        Assert.Contains("PDF", ext);
        Assert.False(FinalReportPolicy.ValidateProjectFile("fake.pdf", 1000, Zip, out var kind));
        Assert.Contains("không khớp", kind);
        Assert.False(FinalReportPolicy.ValidateProjectFile("big.pdf", FinalReportPolicy.MaxProjectFileBytes + 1, Pdf, out _));
        Assert.False(FinalReportPolicy.ValidateProjectFile("empty.pdf", 0, Pdf, out _));
    }

    // ----- Bình luận -----

    [Fact]
    public void GroupSupervisorReviewerAndFacultyComment_AdminDoesNot()
    {
        Assert.True(FinalReportPolicy.CanComment(VaiTroHeThong.SinhVien, true, false, false, "DangThucHien", false).Allowed);
        Assert.False(FinalReportPolicy.CanComment(VaiTroHeThong.SinhVien, false, false, false, "DangThucHien", false).Allowed);
        Assert.True(FinalReportPolicy.CanComment(VaiTroHeThong.GiangVien, false, true, false, "DangThucHien", false).Allowed);
        Assert.True(FinalReportPolicy.CanComment(VaiTroHeThong.GiangVien, false, false, true, "ChoChamBaoCaoCuoiKy", false).Allowed);
        Assert.False(FinalReportPolicy.CanComment(VaiTroHeThong.GiangVien, false, false, false, "DangThucHien", false).Allowed);
        Assert.True(FinalReportPolicy.CanComment(VaiTroHeThong.Khoa, false, false, false, "DangThucHien", false).Allowed);
        Assert.False(FinalReportPolicy.CanComment(VaiTroHeThong.Admin, false, false, false, "DangThucHien", false).Allowed);
    }

    [Theory]
    [InlineData("KhongDuDieuKienBaoVe")]
    [InlineData("HoanTat")]
    [InlineData("Rut")]
    public void NoCommentsOnFinishedTopics(string status) =>
        Assert.False(FinalReportPolicy.CanComment(VaiTroHeThong.Khoa, false, false, false, status, false).Allowed);

    [Fact]
    public void OnlyTheSupervisorHidesComments()
    {
        Assert.True(FinalReportPolicy.CanHideComment(VaiTroHeThong.GiangVien, true));
        Assert.False(FinalReportPolicy.CanHideComment(VaiTroHeThong.GiangVien, false));
        Assert.False(FinalReportPolicy.CanHideComment(VaiTroHeThong.Khoa, true));
        Assert.False(FinalReportPolicy.CanHideComment(VaiTroHeThong.SinhVien, true));
    }

    // ----- Chấm điểm -----

    [Fact]
    public void GradingNeedsApprovedReportAnOpenWindowAndAnUnlockedScore()
    {
        Assert.True(FinalReportPolicy.CanGrade("DiemGVHD", "ChoChamBaoCaoCuoiKy", false, false, MilestoneWindowState.Open).Allowed);
        Assert.True(FinalReportPolicy.CanGrade("DiemGVPB", "ChoChamBaoCaoCuoiKy", false, false, MilestoneWindowState.OverdueSoft).Allowed);
        Assert.False(FinalReportPolicy.CanGrade("DiemGVHD", "ChoGVHDDuyetBaoCaoCuoiKy", false, false, MilestoneWindowState.Open).Allowed);
        Assert.False(FinalReportPolicy.CanGrade("DiemGVHD", "DuDieuKienBaoVe", false, false, MilestoneWindowState.Open).Allowed);
        Assert.False(FinalReportPolicy.CanGrade("DiemGVHD", "ChoChamBaoCaoCuoiKy", false, true, MilestoneWindowState.Open).Allowed);
        Assert.False(FinalReportPolicy.CanGrade("DiemGVHD", "ChoChamBaoCaoCuoiKy", true, false, MilestoneWindowState.Open).Allowed);
        Assert.False(FinalReportPolicy.CanGrade("DiemKhac", "ChoChamBaoCaoCuoiKy", false, false, MilestoneWindowState.Open).Allowed);
    }

    [Theory]
    [InlineData(MilestoneWindowState.NotYetOpen)]
    [InlineData(MilestoneWindowState.OverdueHard)]
    [InlineData(MilestoneWindowState.OutsidePeriod)]
    public void GradingIsBlockedOutsideTheMilestoneWindow(MilestoneWindowState window)
    {
        var check = FinalReportPolicy.CanGrade("DiemGVPB", "ChoChamBaoCaoCuoiKy", false, false, window);
        Assert.False(check.Allowed);
        Assert.NotEmpty(check.Error!);
    }

    [Theory]
    [InlineData(0, true, 0)]
    [InlineData(10, true, 10)]
    [InlineData(8.456, true, 8.46)]
    [InlineData(8.454, true, 8.45)]
    [InlineData(-0.1, false, 0)]
    [InlineData(10.01, false, 0)]
    public void ScoreIsZeroToTenRoundedToTwoDecimals(double score, bool valid, double expected)
    {
        var check = FinalReportPolicy.ValidateScore((decimal)score, "Nhận xét", out var rounded);
        Assert.Equal(valid, check.Allowed);
        if (valid) Assert.Equal((decimal)expected, rounded);
    }

    [Fact]
    public void ScoreNeedsAValueAndAComment()
    {
        Assert.False(FinalReportPolicy.ValidateScore(null, "Nhận xét", out _).Allowed);
        Assert.False(FinalReportPolicy.ValidateScore(7, null, out _).Allowed);
        Assert.False(FinalReportPolicy.ValidateScore(7, "   ", out _).Allowed);
        Assert.False(FinalReportPolicy.ValidateScore(7, new string('x', 4001), out _).Allowed);
        Assert.Equal(422, FinalReportPolicy.ValidateScore(11, "ok", out _).Status);
    }

    [Fact]
    public void ScoreTypeMapsToItsMilestone()
    {
        Assert.Equal(MilestoneCodes.GradeSupervisor, FinalReportPolicy.MilestoneForScore("DiemGVHD"));
        Assert.Equal(MilestoneCodes.GradeReviewer, FinalReportPolicy.MilestoneForScore("DiemGVPB"));
        Assert.True(FinalReportPolicy.IsValidScoreType("DiemGVHD"));
        Assert.False(FinalReportPolicy.IsValidScoreType("DiemHoiDong"));
    }

    [Theory]
    [InlineData(VaiTroHeThong.Khoa, false, false, true)]
    [InlineData(VaiTroHeThong.GiangVien, true, false, true)]
    [InlineData(VaiTroHeThong.GiangVien, false, false, false)]
    [InlineData(VaiTroHeThong.Admin, false, false, false)]
    [InlineData(VaiTroHeThong.SinhVien, false, false, false)]
    [InlineData(VaiTroHeThong.SinhVien, false, true, true)]
    public void ScoresAreIndependentBetweenGraders(VaiTroHeThong role, bool owner, bool published, bool expected) =>
        Assert.Equal(expected, FinalReportPolicy.CanSeeScore(role, owner, published));

    [Theory]
    [InlineData(true, true, true, true)]
    [InlineData(true, true, false, false)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, true, false)]
    public void FacultyApprovalNeedsApprovalAndBothLockedScores(bool approved, bool supervisor, bool reviewer, bool expected) =>
        Assert.Equal(expected, FinalReportPolicy.IsReadyForFacultyApproval(approved, supervisor, reviewer));

    [Theory]
    [InlineData(8, 6, 2)]
    [InlineData(6, 8, 2)]
    [InlineData(7.5, 7.5, 0)]
    public void ScoreGapIsAbsolute(double a, double b, double expected) =>
        Assert.Equal((decimal)expected, FinalReportPolicy.ScoreGap((decimal)a, (decimal)b));

    [Theory]
    [InlineData(2.5, 2.0, true)]
    [InlineData(2.0, 2.0, false)]
    [InlineData(1.5, 2.0, false)]
    [InlineData(0.01, 0.0, true)]
    [InlineData(0.0, 0.0, false)]
    public void GapOnlyExceedsWhenStrictlyAboveThreshold(double gap, double threshold, bool expected) =>
        Assert.Equal(expected, FinalReportPolicy.GapExceedsThreshold((decimal)gap, (decimal)threshold));

    private const string Waiting = "ChoChamBaoCaoCuoiKy";

    // DiemDat = 5, ngưỡng lệch = 2.
    private static FinalReportPolicy.ScoreAssessment Assess(double supervisor, double reviewer) =>
        FinalReportPolicy.Assess((decimal)supervisor, (decimal)reviewer, 5m, 2m);

    [Theory]
    [InlineData(7.0, 6.5, "DongThuan")]
    [InlineData(9.0, 5.5, "LechLon")]
    [InlineData(5.5, 4.5, "BatDongKetLuan")]
    [InlineData(4.5, 5.5, "BatDongKetLuan")]
    [InlineData(4.0, 3.5, "CungKhongDat")]
    [InlineData(5.0, 5.0, "DongThuan")]
    [InlineData(7.0, 5.0, "DongThuan")]
    [InlineData(7.01, 5.0, "LechLon")]
    [InlineData(4.99, 5.0, "BatDongKetLuan")]
    [InlineData(2.0, 8.0, "BatDongKetLuan")]
    [InlineData(0.0, 4.9, "CungKhongDat")]
    public void VerdictComesFromPassScoreAndGap(double supervisor, double reviewer, string expected) =>
        Assert.Equal(expected, Assess(supervisor, reviewer).Verdict);

    [Fact]
    public void AverageDoesNotHideDisagreement()
    {
        // 9 và 3 có trung bình 6 (qua điểm đạt 5) nhưng một người không đạt nên phải là bất đồng.
        Assert.Equal("BatDongKetLuan", Assess(9, 3).Verdict);
    }

    [Fact]
    public void BothFailingTakesPriorityOverLargeGap() => Assert.Equal("CungKhongDat", Assess(4.9, 0).Verdict);

    [Fact]
    public void AssessmentReportsGapAndEachVerdict()
    {
        var a = Assess(5.5, 4.5);
        Assert.Equal(1m, a.Gap);
        Assert.True(a.SupervisorPasses);
        Assert.False(a.ReviewerPasses);
        Assert.False(a.GapExceeded);
    }

    [Theory]
    [InlineData("DongThuan", false)]
    [InlineData("LechLon", true)]
    [InlineData("BatDongKetLuan", true)]
    [InlineData("CungKhongDat", false)]
    public void OnlyDisagreementOrLargeGapNeedsAReason(string verdict, bool expected) =>
        Assert.Equal(expected, FinalReportPolicy.ApprovalNeedsReason(verdict));

    [Fact]
    public void FacultyApprovalNeverHappensAutomaticallyAndNeedsBothScores()
    {
        var ok = Assess(7, 6.5);
        Assert.True(FinalReportPolicy.CanApproveDefense(Waiting, false, true, true, ok, null).Allowed);
        Assert.False(FinalReportPolicy.CanApproveDefense(Waiting, false, true, false, ok, null).Allowed);
        Assert.False(FinalReportPolicy.CanApproveDefense(Waiting, false, false, true, ok, null).Allowed);
        Assert.False(FinalReportPolicy.CanApproveDefense(Waiting, false, true, true, null, null).Allowed);
        Assert.False(FinalReportPolicy.CanApproveDefense(Waiting, true, true, true, ok, null).Allowed);
    }

    [Theory]
    [InlineData("DangThucHien")]
    [InlineData("ChoGVHDDuyetBaoCaoCuoiKy")]
    [InlineData("DuDieuKienBaoVe")]
    [InlineData("KhongDuDieuKienBaoVe")]
    public void FacultyApprovalOnlyFromTheGradingStage(string status) =>
        Assert.False(FinalReportPolicy.CanApproveDefense(status, false, true, true, Assess(7, 6.5), "ok").Allowed);

    [Theory]
    [InlineData(9.0, 5.5)]
    [InlineData(5.5, 4.5)]
    public void DisagreementOrLargeGapNeedsAReasonToApprove(double supervisor, double reviewer)
    {
        var a = Assess(supervisor, reviewer);
        var missing = FinalReportPolicy.CanApproveDefense(Waiting, false, true, true, a, "  ");
        Assert.False(missing.Allowed);
        Assert.Equal(422, missing.Status);
        Assert.True(FinalReportPolicy.CanApproveDefense(Waiting, false, true, true, a, "Đã xem lại cả hai nhận xét").Allowed);
        Assert.False(FinalReportPolicy.CanApproveDefense(Waiting, false, true, true, a, new string('a', FinalReportPolicy.MaxReasonLength + 1)).Allowed);
    }

    [Fact]
    public void ConsensusApprovesWithoutAReason() =>
        Assert.True(FinalReportPolicy.CanApproveDefense(Waiting, false, true, true, Assess(7, 6.5), null).Allowed);

    [Fact]
    public void BothFailingCannotBeApprovedEvenWithAReason()
    {
        var check = FinalReportPolicy.CanApproveDefense(Waiting, false, true, true, Assess(4, 3.5), "Khoa cho bảo vệ");
        Assert.False(check.Allowed);
        Assert.Equal(409, check.Status);
    }

    [Fact]
    public void ReopeningAScoreNeedsLockedScoreWaitingStageAndReason()
    {
        const string waiting = "ChoChamBaoCaoCuoiKy";
        Assert.True(FinalReportPolicy.CanReopenScore("DiemGVPB", waiting, false, true, "Chênh lệch lớn, cần xem lại").Allowed);
        Assert.False(FinalReportPolicy.CanReopenScore("DiemGVPB", waiting, false, false, "lý do").Allowed);
        Assert.False(FinalReportPolicy.CanReopenScore("DiemGVPB", waiting, false, true, " ").Allowed);
        Assert.False(FinalReportPolicy.CanReopenScore("DiemGVPB", "DuDieuKienBaoVe", false, true, "lý do").Allowed);
        Assert.False(FinalReportPolicy.CanReopenScore("DiemGVPB", waiting, true, true, "lý do").Allowed);
        Assert.False(FinalReportPolicy.CanReopenScore("DiemHoiDong", waiting, false, true, "lý do").Allowed);
    }

    // ----- Khoa: quá hạn, gia hạn, không đủ điều kiện -----

    [Theory]
    [InlineData("DangThucHien", true)]
    [InlineData("ChoGVHDDuyetBaoCaoCuoiKy", true)]
    [InlineData("ChoChamBaoCaoCuoiKy", true)]
    [InlineData("DuDieuKienBaoVe", false)]
    [InlineData("KhongDuDieuKienBaoVe", false)]
    [InlineData("ChoXacNhanThucHien", false)]
    public void IneligibleIsDeclaredOnlyBeforeScoresAreComplete(string status, bool expected) =>
        Assert.Equal(expected, FinalReportPolicy.CanDeclareIneligible(status, false).Allowed);

    [Fact]
    public void ExtensionsMatchTheStageTheTopicIsIn()
    {
        Assert.True(FinalReportPolicy.CanExtend(MilestoneCodes.FinalReport, "DangThucHien", false).Allowed);
        Assert.True(FinalReportPolicy.CanExtend(MilestoneCodes.FinalReport, "ChoGVHDDuyetBaoCaoCuoiKy", false).Allowed);
        Assert.False(FinalReportPolicy.CanExtend(MilestoneCodes.FinalReport, "ChoChamBaoCaoCuoiKy", false).Allowed);
        Assert.True(FinalReportPolicy.CanExtend(MilestoneCodes.GradeSupervisor, "ChoChamBaoCaoCuoiKy", false).Allowed);
        Assert.True(FinalReportPolicy.CanExtend(MilestoneCodes.GradeSupervisor, "ChoGVHDDuyetBaoCaoCuoiKy", false).Allowed);
        Assert.False(FinalReportPolicy.CanExtend(MilestoneCodes.GradeSupervisor, "DangThucHien", false).Allowed);
        Assert.False(FinalReportPolicy.CanExtend(MilestoneCodes.GradeReviewer, "ChoGVHDDuyetBaoCaoCuoiKy", false).Allowed);
        Assert.True(FinalReportPolicy.CanExtend(MilestoneCodes.GradeReviewer, "ChoChamBaoCaoCuoiKy", false).Allowed);
        Assert.False(FinalReportPolicy.CanExtend(MilestoneCodes.GradeReviewer, "DangThucHien", false).Allowed);
        Assert.Equal(422, FinalReportPolicy.CanExtend("BaoVe", "DangThucHien", false).Status);
    }

    [Fact]
    public void ReviewerMustDifferFromSupervisorAndNotBeLocked()
    {
        Assert.True(FinalReportPolicy.CanAssignReviewer("DangThucHien", false, 10, 20, false).Allowed);
        Assert.True(FinalReportPolicy.CanAssignReviewer("ChoChamBaoCaoCuoiKy", false, 10, 20, false).Allowed);
        var same = FinalReportPolicy.CanAssignReviewer("DangThucHien", false, 10, 10, false);
        Assert.False(same.Allowed);
        Assert.Equal(422, same.Status);
        Assert.False(FinalReportPolicy.CanAssignReviewer("ChoChamBaoCaoCuoiKy", false, 10, 20, true).Allowed);
        Assert.False(FinalReportPolicy.CanAssignReviewer("DuDieuKienBaoVe", false, 10, 20, false).Allowed);
        Assert.False(FinalReportPolicy.CanAssignReviewer("DangThucHien", false, 10, 0, false).Allowed);
    }

    // ----- Nhắc hạn -----

    [Theory]
    [InlineData(7.0, 7)]
    [InlineData(6.2, 7)]
    [InlineData(3.0, 3)]
    [InlineData(2.5, 3)]
    [InlineData(1.0, 1)]
    [InlineData(0.3, 1)]
    [InlineData(5.0, null)]
    [InlineData(10.0, null)]
    public void RemindersFireOnTMinus7_3_1(double daysLeft, int? expected)
    {
        var now = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
        Assert.Equal(expected, FinalReportPolicy.ReminderDay(now, now.AddDays(daysLeft)));
    }

    [Fact]
    public void NoReminderAfterTheDeadlineAndKeysDifferPerDeadline()
    {
        var now = new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
        Assert.Null(FinalReportPolicy.ReminderDay(now, now.AddMinutes(-1)));
        var key = FinalReportPolicy.ReminderKey("bccuoiky", 5, "BaoCaoCuoiKy", now, "T7");
        Assert.NotEqual(key, FinalReportPolicy.ReminderKey("bccuoiky", 5, "BaoCaoCuoiKy", now.AddDays(3), "T7"));
        Assert.NotEqual(key, FinalReportPolicy.ReminderKey("bccuoiky", 5, "BaoCaoCuoiKy", now, "T3"));
        Assert.True(key.Length <= 120);
    }
}
