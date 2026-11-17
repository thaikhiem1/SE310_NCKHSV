using NckhManagement.Api.Models.DTOs.TopicApprovals;
using NckhManagement.Api.Services.TopicApprovals;
using Xunit;

namespace NckhManagement.Api.Tests;

public class TopicApprovalPolicyTests
{
    [Fact]
    public void FormatsTopicDisplayCodeStandardly()
    {
        Assert.Equal("DT-001", TopicApprovalPolicy.FormatTopicCode(1));
        Assert.Equal("DT-027", TopicApprovalPolicy.FormatTopicCode(27));
        Assert.Equal("DT-120", TopicApprovalPolicy.FormatTopicCode(120));
    }

    [Theory]
    [InlineData("ChoKhoa", true)]
    [InlineData("ChoKhoa", true)]
    [InlineData("CanSuaDeXuat", false)]
    [InlineData("ChoNopDeCuong", false)]
    [InlineData("BiTuChoi", false)]
    [InlineData("ChoGVHDXacNhan", false)]
    [InlineData(null, false)]
    public void OnlyTopicsWaitingForFacultyCanBeDecided(string? status, bool expected) =>
        Assert.Equal(expected, TopicApprovalPolicy.CanFacultyDecide(status));

    [Theory]
    [InlineData("Duyet", true, false)]
    [InlineData("YeuCauSua", true, true)]
    [InlineData("TuChoi", true, true)]
    [InlineData("Invalid", false, false)]
    [InlineData(null, false, false)]
    public void ValidatesDecisionAndMandatoryReason(string? decision, bool valid, bool needsReason)
    {
        Assert.Equal(valid, TopicApprovalPolicy.IsValidDecision(decision));
        if (valid)
            Assert.Equal(needsReason, TopicApprovalPolicy.NeedsReason(decision));
    }

    [Fact]
    public void ApprovalLocksGroupAndSupervisorAndInitializesWorkspaceWithoutLockingTitle()
    {
        var outcome = TopicApprovalPolicy.ResolveOutcome(TopicApprovalPolicy.DecisionApprove);

        Assert.Equal("ChoNopDeCuong", outcome.NextStatus);
        Assert.True(outcome.LockGroupAndSupervisor);
        Assert.False(outcome.LockTopicTitle);
        Assert.False(outcome.ArchiveRejected);
        Assert.True(outcome.InitializeWorkspace);
        Assert.False(outcome.CreateAcademicRestriction);
    }

    [Fact]
    public void RejectionArchivesWithLabelAndDoesNotCreateAcademicRestriction()
    {
        var outcome = TopicApprovalPolicy.ResolveOutcome(TopicApprovalPolicy.DecisionReject);

        Assert.Equal("BiTuChoi", outcome.NextStatus);
        Assert.False(outcome.LockGroupAndSupervisor);
        Assert.False(outcome.LockTopicTitle);
        Assert.True(outcome.ArchiveRejected);
        Assert.False(outcome.InitializeWorkspace);
        Assert.False(outcome.CreateAcademicRestriction);
    }

    [Fact]
    public void BatchApproveSummarizesPartialSuccessesWhenOneTopicFails()
    {
        var items = new[]
        {
            new FacultyBatchApproveItemResult(1, "DT-001", "Đề tài 1", 10, true, "DaDuyet", true, false, true, true, "Thành công"),
            new FacultyBatchApproveItemResult(2, "DT-002", "Đề tài 2", 11, false, "DaDuyet", true, false, false, false, "Đề tài không ở trạng thái chờ Khoa duyệt."),
            new FacultyBatchApproveItemResult(3, "DT-003", "Đề tài 3", 12, true, "DaDuyet", true, false, true, true, "Thành công")
        };

        var summary = TopicApprovalPolicy.BuildBatchResponse(items);

        Assert.Equal(3, summary.TongSo);
        Assert.Equal(2, summary.SoThanhCong);
        Assert.Equal(1, summary.SoThatBai);
        Assert.Equal(3, summary.KetQua.Length);
    }
}
