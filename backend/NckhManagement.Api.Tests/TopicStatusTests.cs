using Xunit;
using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Services.GroupResearch;
using NckhManagement.Api.Services.TopicApprovals;
using NckhManagement.Api.Services.TopicExceptions;

namespace NckhManagement.Api.Tests;

public sealed class TopicStatusTests
{
    [Theory]
    [InlineData("NhapDeXuat", false)]
    [InlineData("GVDang", false)]
    [InlineData("ChoGVHD", false)]
    [InlineData("BiTuChoi", false)]
    [InlineData("Rut", false)]
    [InlineData("ChoKhoa", true)]
    [InlineData("CanSuaDeXuat", true)]
    [InlineData("ChoNopDeCuong", true)]
    public void SupervisorQuotaCountsOnlyTopicsPastSupervisorAcceptance(string status, bool counts) =>
        Assert.Equal(counts, TrangThaiDeTai.CountsAsAccepted(status));

    [Theory]
    [InlineData("ChoNopDeCuong", true)]
    [InlineData("ChoKhoa", false)]
    [InlineData("CanSuaDeXuat", false)]
    [InlineData("GVDang", false)]
    public void OnlyApprovedTopicsAreLocked(string status, bool locked) =>
        Assert.Equal(locked, TrangThaiDeTai.IsLocked(status));

    [Fact]
    public void FacultyApprovalMovesTopicToWaitingForOutline()
    {
        // Khoa duyệt khóa nhóm và GVHD rồi sang chờ nộp đề cương; chỉ trạng thái này mới nhận yêu cầu ngoại lệ.
        var outcome = GroupResearchPolicy.ResolveFacultyDecisionOutcome(GroupResearchPolicy.FacultyApprove);
        Assert.Equal(TrangThaiDeTai.ChoNopDeCuong, outcome.NextStatus);
        Assert.True(TopicExceptionPolicy.CanTopicAcceptException(outcome.NextStatus, outcome.LockGroupAndSupervisor, false));
        Assert.Equal(TrangThaiDeTai.ChoNopDeCuong, TopicApprovalPolicy.StatusApproved);
    }

    [Fact]
    public void PostedTopicRejectedByFacultyIsReopenedNeverResurrected()
    {
        // Khoa từ chối là trạng thái kết thúc, không quay về danh mục.
        var outcome = GroupResearchPolicy.ResolveFacultyDecisionOutcome(GroupResearchPolicy.FacultyReject);
        Assert.Equal(TrangThaiDeTai.BiTuChoi, outcome.NextStatus);
        Assert.True(outcome.ArchiveRejected);
    }

    [Theory]
    [InlineData("SV_DeXuat", "BiTuChoi", true)]
    [InlineData("GV_DeXuat", "BiTuChoi", true)]
    [InlineData("SV_DeXuat", "Rut", true)]
    [InlineData("SV_DeXuat", "NhapDeXuat", true)]
    [InlineData("GV_DeXuat", "NhapDeXuat", false)]
    [InlineData("SV_DeXuat", "ChoGVHD", false)]
    [InlineData("SV_DeXuat", "ChoKhoa", false)]
    [InlineData("SV_DeXuat", "CanSuaDeXuat", false)]
    [InlineData("SV_DeXuat", "ChoNopDeCuong", false)]
    public void GroupMayReleaseOnlyFinishedOrRejectedDrafts(string source, string status, bool expected) =>
        Assert.Equal(expected, GroupResearchPolicy.CanReleaseTopic(source, status));
}
