using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.TopicExceptions;
using Xunit;

namespace NckhManagement.Api.Tests;

public class TopicExceptionPolicyTests
{
    [Fact]
    public void FormatsRequestDisplayCodeStandardly()
    {
        Assert.Equal("NL-001", TopicExceptionPolicy.FormatRequestCode(1));
        Assert.Equal("NL-028", TopicExceptionPolicy.FormatRequestCode(28));
        Assert.Equal("NL-105", TopicExceptionPolicy.FormatRequestCode(105));
    }

    [Theory]
    [InlineData("RutNhom", "RutNhom", true)]
    [InlineData("RoiNhom", "RutNhom", true)]
    [InlineData("RutDeTai", "RutDeTai", true)]
    [InlineData("DoiGVHD", "DoiGVHD", true)]
    [InlineData("DoiThanhVien", "DoiThanhVien", true)]
    [InlineData("ThayDoiThanhVien", "DoiThanhVien", true)]
    [InlineData("DoiChuNhiem", "DoiChuNhiem", true)]
    [InlineData("DoiTenDeTai", "DoiTenDeTai", true)]
    [InlineData("KhongHopLe", "KhongHopLe", false)]
    [InlineData(null, "", false)]
    public void NormalizesAndValidatesAllSixExceptionTypes(string? rawKind, string expectedNormalized, bool expectedValid)
    {
        var normalized = TopicExceptionPolicy.NormalizeExceptionKind(rawKind);
        Assert.Equal(expectedNormalized, normalized);
        Assert.Equal(expectedValid, TopicExceptionPolicy.IsValidExceptionKind(rawKind));
    }

    [Theory]
    [InlineData("ChoNopDeCuong", true, false, true)]
    [InlineData("ChoNopDeCuong", false, false, false)]
    [InlineData("ChoNopDeCuong", true, true, false)]
    [InlineData("ChoKhoa", true, false, false)]
    [InlineData("Rut", true, true, false)]
    public void OnlyApprovedAndLockedTopicsAcceptExceptionRequests(
        string? status,
        bool lockedGroupAndSupervisor,
        bool archived,
        bool expected) =>
        Assert.Equal(
            expected,
            TopicExceptionPolicy.CanTopicAcceptException(status, lockedGroupAndSupervisor, archived));

    [Theory]
    [InlineData(VaiTroHeThong.SinhVien, true, true, false, "RutNhom", true)]
    [InlineData(VaiTroHeThong.SinhVien, true, true, false, "RutDeTai", true)]
    [InlineData(VaiTroHeThong.SinhVien, true, true, false, "DoiGVHD", true)]
    [InlineData(VaiTroHeThong.SinhVien, true, true, false, "DoiThanhVien", true)]
    [InlineData(VaiTroHeThong.SinhVien, true, true, false, "DoiChuNhiem", true)]
    [InlineData(VaiTroHeThong.SinhVien, true, true, false, "DoiTenDeTai", true)]
    [InlineData(VaiTroHeThong.SinhVien, false, true, false, "RutNhom", true)]
    [InlineData(VaiTroHeThong.SinhVien, false, true, false, "DoiGVHD", false)]
    [InlineData(VaiTroHeThong.SinhVien, false, false, false, "RutNhom", false)]
    [InlineData(VaiTroHeThong.GiangVien, false, false, true, "DoiGVHD", true)]
    [InlineData(VaiTroHeThong.GiangVien, false, false, true, "DoiTenDeTai", true)]
    [InlineData(VaiTroHeThong.GiangVien, false, false, true, "RutDeTai", true)]
    [InlineData(VaiTroHeThong.GiangVien, false, false, false, "DoiGVHD", false)]
    public void EnforcesSubmissionAuthorizationForRelatedStudentsAndSupervisors(
        VaiTroHeThong role,
        bool isGroupLeader,
        bool isGroupMember,
        bool isActiveSupervisor,
        string kind,
        bool expected) =>
        Assert.Equal(
            expected,
            TopicExceptionPolicy.CanActorSubmitException(role, isGroupLeader, isGroupMember, isActiveSupervisor, kind));

    [Theory]
    [InlineData(VaiTroHeThong.Khoa, true)]
    [InlineData(VaiTroHeThong.SinhVien, false)]
    [InlineData(VaiTroHeThong.GiangVien, false)]
    [InlineData(VaiTroHeThong.Admin, false)]
    public void OnlyFacultyRoleCanApproveOrRejectExceptions(VaiTroHeThong role, bool expected) =>
        Assert.Equal(expected, TopicExceptionPolicy.CanActorApproveOrReject(role));

    [Fact]
    public void SupervisorChangeBlocksReviewerConflictDuplicateAndOverCapacity()
    {
        var sameSupervisor = TopicExceptionPolicy.ValidateSupervisorConstraint(
            currentSupervisorId: 10,
            newSupervisorId: 10,
            activeGuidedCount: 1,
            maxTopicsLimit: 5,
            isReviewerForSameTopic: false);
        Assert.False(sameSupervisor.Valid);

        var reviewerConflict = TopicExceptionPolicy.ValidateSupervisorConstraint(
            currentSupervisorId: 10,
            newSupervisorId: 12,
            activeGuidedCount: 1,
            maxTopicsLimit: 5,
            isReviewerForSameTopic: true);
        Assert.False(reviewerConflict.Valid);
        Assert.Contains("GVPB", reviewerConflict.Error);

        var overLimit = TopicExceptionPolicy.ValidateSupervisorConstraint(
            currentSupervisorId: 10,
            newSupervisorId: 15,
            activeGuidedCount: 5,
            maxTopicsLimit: 5,
            isReviewerForSameTopic: false);
        Assert.False(overLimit.Valid);
        Assert.Contains("giới hạn", overLimit.Error);

        var valid = TopicExceptionPolicy.ValidateSupervisorConstraint(
            currentSupervisorId: 10,
            newSupervisorId: 18,
            activeGuidedCount: 2,
            maxTopicsLimit: 5,
            isReviewerForSameTopic: false);
        Assert.True(valid.Valid);
        Assert.Null(valid.Error);
    }

    [Theory]
    [InlineData(3, "ThemThanhVien", 1, 5, true, 4)]
    [InlineData(5, "ThemThanhVien", 1, 5, false, 6)]
    [InlineData(2, "BoThanhVien", 2, 5, false, 1)]
    [InlineData(3, "BoThanhVien", 2, 5, true, 2)]
    [InlineData(3, "RutNhom", 2, 5, true, 2)]
    [InlineData(3, "ThayTheThanhVien", 2, 5, true, 3)]
    public void MemberCountValidationEnforcesMinAndMaxBounds(
        int currentCount,
        string action,
        int minMembers,
        int maxMembers,
        bool expectedValid,
        int expectedNextCount)
    {
        var result = TopicExceptionPolicy.ValidateMemberCountAfterChange(
            currentCount,
            action,
            minMembers,
            maxMembers);

        Assert.Equal(expectedValid, result.Valid);
        Assert.Equal(expectedNextCount, result.NextCount);
    }

    [Fact]
    public void ApprovedExceptionAppliesTemporaryUnlockAndRelocksTopicAfterChange()
    {
        foreach (var kind in new[]
                 {
                     TopicExceptionPolicy.KindLeaveGroup,
                     TopicExceptionPolicy.KindChangeSupervisor,
                     TopicExceptionPolicy.KindChangeMember,
                     TopicExceptionPolicy.KindChangeLeader,
                     TopicExceptionPolicy.KindChangeTitle
                 })
        {
            var outcome = TopicExceptionPolicy.ResolvePostApprovalLockState(
                kind,
                previousLockGroupAndSupervisor: true,
                previousLockTitle: false);

            Assert.Equal("ChoNopDeCuong", outcome.NextTopicStatus);
            Assert.True(outcome.TemporaryUnlockApplied);
            Assert.True(outcome.RelockGroupAndSupervisor);
            Assert.False(outcome.ArchiveTopic);
            Assert.False(outcome.CreateAcademicBan);
        }
    }

    [Fact]
    public void ApprovedWithdrawalTransitionsToWithdrawnArchivesAndDoesNotCreateBan()
    {
        var outcome = TopicExceptionPolicy.ResolvePostApprovalLockState(
            TopicExceptionPolicy.KindWithdrawTopic,
            previousLockGroupAndSupervisor: true,
            previousLockTitle: false);

        Assert.Equal("Rut", outcome.NextTopicStatus);
        Assert.True(outcome.TemporaryUnlockApplied);
        Assert.True(outcome.RelockGroupAndSupervisor);
        Assert.True(outcome.RelockTitle);
        Assert.True(outcome.ArchiveTopic);
        Assert.False(outcome.CreateAcademicBan);
    }
}
