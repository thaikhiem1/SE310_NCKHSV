using NckhManagement.Api.Models.DTOs.TopicApprovals;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.TopicApprovals;

public static class TopicApprovalPolicy
{
    // Dùng bộ trạng thái chuẩn của đề tài (TrangThaiDeTai). Khoa duyệt xong là khóa nhóm và GVHD, chờ nộp đề cương.
    public const string StatusPendingFaculty = TrangThaiDeTai.ChoKhoa;
    public const string StatusRevisionRequested = TrangThaiDeTai.CanSuaDeXuat;
    public const string StatusApproved = TrangThaiDeTai.ChoNopDeCuong;
    public const string StatusRejected = TrangThaiDeTai.BiTuChoi;

    public const string DecisionApprove = "Duyet";
    public const string DecisionRequestRevision = "YeuCauSua";
    public const string DecisionReject = "TuChoi";

    public const string WorkspaceDocumentType = "KhongGianTaiLieu";
    public const string WorkspaceDocumentStatus = "DaKhoiTao";

    public static string FormatTopicCode(int topicId) =>
        $"DT-{topicId:D3}";

    public static bool CanFacultyDecide(string? currentStatus) =>
        currentStatus is StatusPendingFaculty;

    public static bool IsValidDecision(string? decision) =>
        decision is DecisionApprove or DecisionRequestRevision or DecisionReject;

    public static bool NeedsReason(string? decision) =>
        decision is DecisionRequestRevision or DecisionReject;

    public static (
        string NextStatus,
        bool LockGroupAndSupervisor,
        bool LockTopicTitle,
        bool ArchiveRejected,
        bool InitializeWorkspace,
        bool CreateAcademicRestriction) ResolveOutcome(string decision) =>
        decision switch
        {
            DecisionApprove => (
                NextStatus: StatusApproved,
                LockGroupAndSupervisor: true,
                LockTopicTitle: false,
                ArchiveRejected: false,
                InitializeWorkspace: true,
                CreateAcademicRestriction: false),
            DecisionRequestRevision => (
                NextStatus: StatusRevisionRequested,
                LockGroupAndSupervisor: false,
                LockTopicTitle: false,
                ArchiveRejected: false,
                InitializeWorkspace: false,
                CreateAcademicRestriction: false),
            DecisionReject => (
                NextStatus: StatusRejected,
                LockGroupAndSupervisor: false,
                LockTopicTitle: false,
                ArchiveRejected: true,
                InitializeWorkspace: false,
                CreateAcademicRestriction: false),
            _ => throw new ArgumentOutOfRangeException(nameof(decision), decision, "Kết quả xét duyệt không hợp lệ.")
        };

    public static FacultyBatchApproveResponse BuildBatchResponse(
        IEnumerable<FacultyBatchApproveItemResult> items)
    {
        var array = items.ToArray();
        var succeeded = array.Count(x => x.ThanhCong);
        var failed = array.Length - succeeded;
        return new FacultyBatchApproveResponse(array.Length, succeeded, failed, array);
    }
}
