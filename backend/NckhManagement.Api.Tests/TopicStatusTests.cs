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

    [Theory]
    [InlineData("ChoNopDeCuong", true)]
    [InlineData("ChoGVHDKiemTra", true)]
    [InlineData("DeCuongCanSua", true)]
    [InlineData("ChoPhanCongGVPB", true)]
    [InlineData("ChoPhanBien", true)]
    [InlineData("ChoKhoaXacNhanDeCuong", true)]
    [InlineData("ChoXacNhanThucHien", true)]
    [InlineData("DangThucHien", true)]
    [InlineData("ChoGVHDDuyetBaoCaoCuoiKy", true)]
    [InlineData("ChoChamBaoCaoCuoiKy", true)]
    [InlineData("DuDieuKienBaoVe", true)]
    [InlineData("KhongDuDieuKienBaoVe", false)]
    [InlineData("ChoKhoa", false)]
    [InlineData("CanSuaDeXuat", false)]
    [InlineData("BiTuChoi", false)]
    [InlineData("DeCuongKhongDat", false)]
    [InlineData("Rut", false)]
    public void EveryStageFromApprovalToExecutionIsLocked(string status, bool locked) =>
        Assert.Equal(locked, TrangThaiDeTai.IsLocked(status));

    [Theory]
    [InlineData("BiTuChoi", true)]
    [InlineData("DeCuongKhongDat", true)]
    [InlineData("Rut", true)]
    [InlineData("KhongDuDieuKienBaoVe", true)]
    [InlineData("ChoPhanBien", false)]
    [InlineData("DangThucHien", false)]
    [InlineData("ChoGVHDDuyetBaoCaoCuoiKy", false)]
    [InlineData("ChoChamBaoCaoCuoiKy", false)]
    [InlineData("DuDieuKienBaoVe", false)]
    public void TerminalStatusesAreFinal(string status, bool terminal) =>
        Assert.Equal(terminal, TrangThaiDeTai.IsTerminal(status));

    [Theory]
    [InlineData("ChoPhanBien", true)]
    [InlineData("ChoXacNhanThucHien", true)]
    [InlineData("DangThucHien", true)]
    [InlineData("DeCuongKhongDat", false)]
    [InlineData("Rut", false)]
    public void QuotaCountsOutlineStagesButNotFailedOnes(string status, bool counts) =>
        Assert.Equal(counts, TrangThaiDeTai.CountsAsAccepted(status));

    [Theory]
    [InlineData("ChoPhanBien")]
    [InlineData("ChoGVHDKiemTra")]
    [InlineData("DangThucHien")]
    public void ApprovedExceptionKeepsTheCurrentStatusInsteadOfResettingIt(string current)
    {
        // Ngoại lệ có thể được duyệt khi đề tài đang ở bất kỳ bước nào sau khóa; không được kéo về ChoNopDeCuong.
        var outcome = TopicExceptionPolicy.ResolvePostApprovalLockState(
            TopicExceptionPolicy.KindChangeTitle, previousLockGroupAndSupervisor: true, previousLockTitle: false, current);
        Assert.Equal(current, outcome.NextTopicStatus);
    }

    [Fact]
    public void WithdrawalStillEndsAsWithdrawnWhateverTheStage()
    {
        var outcome = TopicExceptionPolicy.ResolvePostApprovalLockState(
            TopicExceptionPolicy.KindWithdrawTopic, previousLockGroupAndSupervisor: true, previousLockTitle: false, "ChoPhanBien");
        Assert.Equal(TrangThaiDeTai.Rut, outcome.NextTopicStatus);
    }

    [Theory]
    [InlineData("ChoPhanBien", true)]
    [InlineData("DangThucHien", true)]
    [InlineData("ChoKhoa", false)]
    public void ExceptionsAreAcceptedInEveryLockedStage(string status, bool accepted) =>
        Assert.Equal(accepted, TopicExceptionPolicy.CanTopicAcceptException(status, lockedGroupAndSupervisor: true, archived: false));

    [Theory]
    [InlineData("ChoXacNhanThucHien", false)]
    [InlineData("DangThucHien", true)]
    [InlineData("ChoGVHDDuyetBaoCaoCuoiKy", true)]
    [InlineData("ChoChamBaoCaoCuoiKy", true)]
    [InlineData("DuDieuKienBaoVe", true)]
    [InlineData("KhongDuDieuKienBaoVe", true)]
    [InlineData("LuuTru", true)]
    [InlineData("Rut", false)]
    public void ExecutionStartedCoversEveryStageAfterConfirmation(string status, bool started) =>
        Assert.Equal(started, TrangThaiDeTai.HasStartedExecution(status));

    [Fact]
    public void FailedOutlineCanBeReleasedByTheGroup() =>
        Assert.True(GroupResearchPolicy.CanReleaseTopic("SV_DeXuat", TrangThaiDeTai.DeCuongKhongDat));
}

