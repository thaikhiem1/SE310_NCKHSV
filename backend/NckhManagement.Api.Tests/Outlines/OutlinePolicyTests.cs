using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.Outlines;
using Xunit;

namespace NckhManagement.Api.Tests.Outlines;

public sealed class OutlinePolicyTests
{
    [Theory]
    [InlineData("ChoNopDeCuong", true)]
    [InlineData("DeCuongCanSua", true)]
    [InlineData("ChoGVHDKiemTra", false)]
    [InlineData("ChoPhanBien", false)]
    [InlineData("ChoKhoa", false)]
    [InlineData("DeCuongKhongDat", false)]
    public void OnlyWaitingOrReturnedOutlinesCanBeSubmitted(string status, bool expected) =>
        Assert.Equal(expected, OutlinePolicy.CanSubmit(status));

    [Fact]
    public void FirstSubmissionGoesToSupervisorReview()
    {
        var t = OutlinePolicy.Submit(TrangThaiDeTai.ChoNopDeCuong, null);
        Assert.Equal(TrangThaiDeTai.ChoGVHDKiemTra, t.NextStatus);
        Assert.False(t.CountsRound);
    }

    [Fact]
    public void ResubmissionAfterSupervisorReturnGoesBackToSupervisor()
    {
        var t = OutlinePolicy.Submit(TrangThaiDeTai.DeCuongCanSua, OutlineReturnSource.GVHD);
        Assert.Equal(TrangThaiDeTai.ChoGVHDKiemTra, t.NextStatus);
    }

    [Fact]
    public void ResubmissionAfterReviewerRequestGoesStraightBackToReviewer()
    {
        var t = OutlinePolicy.Submit(TrangThaiDeTai.DeCuongCanSua, OutlineReturnSource.GVPB);
        Assert.Equal(TrangThaiDeTai.ChoPhanBien, t.NextStatus);
    }

    [Fact]
    public void SubmittingInWrongStatusIsRejected() =>
        Assert.Throws<InvalidOperationException>(() => OutlinePolicy.Submit(TrangThaiDeTai.ChoPhanBien, null));

    [Fact]
    public void SupervisorPassSendsToReviewerAssignment()
    {
        var t = OutlinePolicy.SupervisorReview(TrangThaiDeTai.ChoGVHDKiemTra, pass: true);
        Assert.Equal(TrangThaiDeTai.ChoPhanCongGVPB, t.NextStatus);
    }

    [Fact]
    public void SupervisorReturnDoesNotCountTowardsReviewRounds()
    {
        var t = OutlinePolicy.SupervisorReview(TrangThaiDeTai.ChoGVHDKiemTra, pass: false);
        Assert.Equal(TrangThaiDeTai.DeCuongCanSua, t.NextStatus);
        Assert.False(t.CountsRound);
        Assert.Equal(OutlineReturnSource.GVHD, t.ReturnSource);
    }

    [Theory]
    [InlineData("ChoPhanBien")]
    [InlineData("ChoKhoa")]
    [InlineData("ChoNopDeCuong")]
    public void SupervisorCannotReviewOutsideTheirStep(string status) =>
        Assert.Throws<InvalidOperationException>(() => OutlinePolicy.SupervisorReview(status, true));

    [Fact]
    public void ReviewerMustDifferFromSupervisor()
    {
        Assert.False(OutlinePolicy.ReviewerIsValid(supervisorId: 5, reviewerId: 5));
        Assert.False(OutlinePolicy.ReviewerIsValid(supervisorId: 5, reviewerId: 0));
        Assert.True(OutlinePolicy.ReviewerIsValid(supervisorId: 5, reviewerId: 6));
    }

    [Theory]
    [InlineData("ChoPhanCongGVPB", true)]
    [InlineData("ChoPhanBien", true)]
    [InlineData("ChoGVHDKiemTra", false)]
    [InlineData("ChoKhoaXacNhanDeCuong", false)]
    public void ReviewerCanBeAssignedOnlyBeforeOrDuringReview(string status, bool expected) =>
        Assert.Equal(expected, OutlinePolicy.CanAssignReviewer(status));

    [Theory]
    [InlineData("Dat")]
    [InlineData("KhongDat")]
    public void ReviewerPassOrFailGoesToFacultyConfirmation(string result)
    {
        var t = OutlinePolicy.ReviewerReview(TrangThaiDeTai.ChoPhanBien, result, roundsUsed: 0, maxRevisionRounds: 2);
        Assert.Equal(TrangThaiDeTai.ChoKhoaXacNhanDeCuong, t.NextStatus);
        Assert.False(t.ForcedFail);
        Assert.False(t.CountsRound);
    }

    [Fact]
    public void ReviewerRevisionWithinLimitReturnsToGroupAndCountsRound()
    {
        var t = OutlinePolicy.ReviewerReview(TrangThaiDeTai.ChoPhanBien, "YeuCauSua", roundsUsed: 1, maxRevisionRounds: 2);
        Assert.Equal(TrangThaiDeTai.DeCuongCanSua, t.NextStatus);
        Assert.True(t.CountsRound);
        Assert.False(t.ForcedFail);
        Assert.Equal(OutlineReturnSource.GVPB, t.ReturnSource);
    }

    [Fact]
    public void ReviewerRevisionBeyondLimitBecomesForcedFailure()
    {
        var t = OutlinePolicy.ReviewerReview(TrangThaiDeTai.ChoPhanBien, "YeuCauSua", roundsUsed: 2, maxRevisionRounds: 2);
        Assert.Equal(TrangThaiDeTai.ChoKhoaXacNhanDeCuong, t.NextStatus);
        Assert.True(t.ForcedFail);
        Assert.True(t.CountsRound);
    }

    [Fact]
    public void ZeroMaxRoundsMeansAnyRevisionRequestFails()
    {
        var t = OutlinePolicy.ReviewerReview(TrangThaiDeTai.ChoPhanBien, "YeuCauSua", roundsUsed: 0, maxRevisionRounds: 0);
        Assert.True(t.ForcedFail);
    }

    [Fact]
    public void ReviewerCannotReviewOutsideTheirStep() =>
        Assert.Throws<InvalidOperationException>(() =>
            OutlinePolicy.ReviewerReview(TrangThaiDeTai.ChoGVHDKiemTra, "Dat", 0, 2));

    [Fact]
    public void UnknownReviewerResultIsRejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            OutlinePolicy.ReviewerReview(TrangThaiDeTai.ChoPhanBien, "Duyet", 0, 2));

    [Fact]
    public void RevisionRoundsCountOnlyReviewerRevisionRequests()
    {
        var history = new (string, string)[]
        {
            ("GVHDKiemTra", "YeuCauSua"),     // GVHD trả về: không tính
            ("GVPBPhanBien", "YeuCauSua"),
            ("GVPBPhanBien", "YeuCauSua"),
            ("GVPBPhanBien", "Dat"),
            ("KhoaXacNhan", "Dat")
        };
        Assert.Equal(2, OutlinePolicy.CountRevisionRounds(history));
    }

    [Theory]
    [InlineData(false, false, "ChoXacNhanThucHien")]
    [InlineData(true, false, "ChoXacNhanThucHien")]
    [InlineData(false, true, "ChoXacNhanThucHien")]
    [InlineData(true, true, "DangThucHien")]
    public void ExecutionStartsOnlyWhenLeaderAndSupervisorBothConfirmed(bool leader, bool supervisor, string expected) =>
        Assert.Equal(expected, OutlinePolicy.StatusAfterExecutionConfirm(leader, supervisor));

    [Theory]
    [InlineData("ChoXacNhanThucHien", true)]
    [InlineData("ChoKhoaXacNhanDeCuong", false)]
    [InlineData("DangThucHien", false)]
    public void ExecutionCanOnlyBeConfirmedWhileWaiting(string status, bool expected) =>
        Assert.Equal(expected, OutlinePolicy.CanConfirmExecution(status));

    [Fact]
    public void FacultyPassMovesToExecutionConfirmation() =>
        Assert.Equal(TrangThaiDeTai.ChoXacNhanThucHien,
            OutlinePolicy.FacultyConfirm(TrangThaiDeTai.ChoKhoaXacNhanDeCuong, pass: true).NextStatus);

    [Fact]
    public void FacultyFailEndsTheTopic()
    {
        var t = OutlinePolicy.FacultyConfirm(TrangThaiDeTai.ChoKhoaXacNhanDeCuong, pass: false);
        Assert.Equal(TrangThaiDeTai.DeCuongKhongDat, t.NextStatus);
        Assert.True(OutlinePolicy.FailureEndsTopic(t.NextStatus));
        Assert.True(TrangThaiDeTai.IsTerminal(t.NextStatus));
    }

    [Theory]
    [InlineData("YeuCauSua")]
    [InlineData("NopLaiMotLan")]
    public void FacultyCanReturnOutlineForRevision(string outcome)
    {
        var transition = OutlinePolicy.FacultyConfirm(TrangThaiDeTai.ChoKhoaXacNhanDeCuong, outcome);
        Assert.Equal(TrangThaiDeTai.DeCuongCanSua, transition.NextStatus);
        Assert.Equal(OutlineReturnSource.Khoa, transition.ReturnSource);
        Assert.False(transition.CountsRound);
    }

    [Theory]
    [InlineData("Dat", false)]
    [InlineData("YeuCauSua", true)]
    [InlineData("KhongDat", true)]
    [InlineData("NopLaiMotLan", true)]
    public void FacultyReasonsAreRequiredForNonPassDecisions(string result, bool required) =>
        Assert.Equal(required, OutlinePolicy.FacultyNeedsReason(result));

    [Theory]
    [InlineData("Dat", true)]
    [InlineData("YeuCauSua", true)]
    [InlineData("KhongDat", true)]
    [InlineData("NopLaiMotLan", true)]
    [InlineData("Unknown", false)]
    public void FacultyDecisionValueMustBeKnown(string result, bool valid) =>
        Assert.Equal(valid, OutlinePolicy.IsValidFacultyResult(result));

    [Fact]
    public void FacultySpecialResubmitRequiresAnotherSupervisorReview()
    {
        var decision = OutlinePolicy.FacultyConfirm(TrangThaiDeTai.ChoKhoaXacNhanDeCuong, "NopLaiMotLan");
        var submitted = OutlinePolicy.Submit(decision.NextStatus, decision.ReturnSource);
        Assert.Equal(TrangThaiDeTai.ChoGVHDKiemTra, submitted.NextStatus);
        Assert.False(submitted.CountsRound);
    }

    [Fact]
    public void FacultyRevisionMustStartFromWaitingStatus() =>
        Assert.Throws<InvalidOperationException>(() =>
            OutlinePolicy.FacultyConfirm(TrangThaiDeTai.ChoPhanBien, "YeuCauSua"));

    [Fact]
    public void FacultyUnknownResultIsRejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            OutlinePolicy.FacultyConfirm(TrangThaiDeTai.ChoKhoaXacNhanDeCuong, "KhongXacDinh"));

    [Fact]
    public void SupervisorReturnsDirectlyToAssignedReviewerAfterFacultyRevision() =>
        Assert.Equal(TrangThaiDeTai.ChoPhanBien,
            OutlinePolicy.SupervisorReview(TrangThaiDeTai.ChoGVHDKiemTra, true, hasActiveReviewer: true).NextStatus);

    [Theory]
    [InlineData("ChoGVHDKiemTra")]
    [InlineData("ChoPhanBien")]
    public void FacultyCannotConfirmBeforeReviewerResult(string status) =>
        Assert.Throws<InvalidOperationException>(() => OutlinePolicy.FacultyConfirm(status, true));

    [Fact]
    public void ReasonsAreRequiredForReturnsAndFailures()
    {
        Assert.True(OutlinePolicy.SupervisorNeedsReason(pass: false));
        Assert.False(OutlinePolicy.SupervisorNeedsReason(pass: true));
        Assert.True(OutlinePolicy.ReviewerNeedsReason("YeuCauSua"));
        Assert.True(OutlinePolicy.ReviewerNeedsReason("KhongDat"));
        Assert.False(OutlinePolicy.ReviewerNeedsReason("Dat"));
        Assert.True(OutlinePolicy.FacultyNeedsReason(pass: false));
        Assert.False(OutlinePolicy.FacultyNeedsReason(pass: true));
        Assert.True(OutlinePolicy.FacultyNeedsReason("YeuCauSua"));
        Assert.True(OutlinePolicy.FacultyNeedsReason("NopLaiMotLan"));
    }

    [Theory]
    [InlineData(true, false, false)]   // GVPB chưa gửi kết quả: không thấy nhận xét GVHD
    [InlineData(true, true, true)]     // GVPB đã gửi: thấy
    [InlineData(false, false, true)]   // vai trò khác: thấy
    public void ReviewerCannotSeeSupervisorCommentsBeforeSubmitting(bool isReviewer, bool submitted, bool expected) =>
        Assert.Equal(expected, OutlinePolicy.CanViewSupervisorComments(isReviewer, submitted));
}
