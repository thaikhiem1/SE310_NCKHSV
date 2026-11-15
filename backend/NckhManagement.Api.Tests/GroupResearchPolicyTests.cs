using NckhManagement.Api.Services.GroupResearch;
using Xunit;

namespace NckhManagement.Api.Tests;

public class GroupResearchPolicyTests
{
    [Theory]
    [InlineData(1, 2, 5, false)]
    [InlineData(2, 2, 5, true)]
    [InlineData(5, 2, 5, true)]
    [InlineData(6, 2, 5, false)]
    public void GroupRequiresMinimumBeforeSubmission(int actual, int minimum, int maximum, bool valid) =>
        Assert.Equal(valid, GroupResearchPolicy.MembersValid(actual, minimum, maximum));

    [Theory]
    [InlineData(1, 1, 2, false)]
    [InlineData(1, 0, 2, true)]
    [InlineData(0, 2, 2, false)]
    public void SupervisorReservationsCountAgainstLimit(int approved, int pending, int limit, bool available) =>
        Assert.Equal(available, GroupResearchPolicy.SupervisorHasCapacity(approved, pending, limit));

    [Theory]
    [InlineData("{\"maNhom\":12,\"loaiThayDoi\":\"BoThanhVien\"}", 12, true)]
    [InlineData("{\"maNhom\":123}", 12, false)]
    [InlineData("{\"maNhom\":\"12\"}", 12, false)]
    [InlineData("{\"maNhom\":12,\"ghiChu\":\"maNhom:123\"}", 123, false)]
    [InlineData("{}", 12, false)]
    [InlineData("not-json", 12, false)]
    [InlineData(null, 12, false)]
    public void MatchesPendingChangeRequestByExactJsonGroupId(string? payload, int groupId, bool expected) =>
        Assert.Equal(expected, GroupResearchPolicy.RequestReferencesGroup(payload, groupId));

    [Fact]
    public void SupervisorApprovalReplacesOnePendingReservation()
    {
        Assert.True(GroupResearchPolicy.SupervisorCanApprove(1, 1, 2));
        Assert.False(GroupResearchPolicy.SupervisorCanApprove(2, 1, 2));
    }

    [Fact]
    public void RejectionAndSimilarityWarningNeedReason()
    {
        Assert.True(GroupResearchPolicy.NeedsDecisionReason(false, 0, 60));
        Assert.True(GroupResearchPolicy.NeedsDecisionReason(true, 65, 60));
        Assert.False(GroupResearchPolicy.NeedsDecisionReason(true, 30, 60));
    }

    [Theory]
    [InlineData("Duyet", true, false)]
    [InlineData("YeuCauSua", true, true)]
    [InlineData("TuChoi", true, true)]
    [InlineData("Khac", false, false)]
    [InlineData(null, false, false)]
    public void FacultyDecisionValidationAndReasonRequirement(string? decision, bool valid, bool needsReason)
    {
        Assert.Equal(valid, GroupResearchPolicy.IsValidFacultyDecision(decision));
        if (valid && decision is not null)
            Assert.Equal(needsReason, GroupResearchPolicy.FacultyDecisionNeedsReason(decision));
    }

    [Fact]
    public void FacultyApprovalLocksGroupAndSupervisorButNotTitle()
    {
        var approved = GroupResearchPolicy.ResolveFacultyDecisionOutcome(GroupResearchPolicy.FacultyApprove);
        Assert.Equal("ChoNopDeCuong", approved.NextStatus);
        Assert.True(approved.LockGroupAndSupervisor);
        Assert.False(approved.LockTopicTitle);
        Assert.False(approved.ArchiveRejected);

        var revision = GroupResearchPolicy.ResolveFacultyDecisionOutcome(GroupResearchPolicy.FacultyRequestRevision);
        Assert.Equal("CanSuaDeXuat", revision.NextStatus);
        Assert.False(revision.LockGroupAndSupervisor);
        Assert.False(revision.ArchiveRejected);

        var rejected = GroupResearchPolicy.ResolveFacultyDecisionOutcome(GroupResearchPolicy.FacultyReject);
        Assert.Equal("BiTuChoi", rejected.NextStatus);
        Assert.False(rejected.LockGroupAndSupervisor);
        Assert.True(rejected.ArchiveRejected);
    }

    [Fact]
    public void FacultyStateTransitionsMatchUc13Rules()
    {
        Assert.True(GroupResearchPolicy.CanFacultyDecide("ChoKhoa"));
        Assert.True(GroupResearchPolicy.CanFacultyDecide("ChoKhoa"));
        Assert.False(GroupResearchPolicy.CanFacultyDecide("CanSuaDeXuat"));
        Assert.False(GroupResearchPolicy.CanFacultyDecide("ChoNopDeCuong"));
        Assert.True(GroupResearchPolicy.CanResubmitToFaculty("CanSuaDeXuat"));
        Assert.False(GroupResearchPolicy.CanResubmitToFaculty("ChoKhoa"));
        Assert.True(GroupResearchPolicy.CanReviseProposal("SV_DeXuat", "CanSuaDeXuat"));
        Assert.False(GroupResearchPolicy.CanReviseProposal("GV_DeXuat", "NhapDeXuat"));
    }
}
