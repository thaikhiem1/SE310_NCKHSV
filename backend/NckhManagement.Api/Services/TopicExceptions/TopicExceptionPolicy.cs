using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.TopicExceptions;

// UC-14 / ISS-28: Quy tắc nghiệp vụ xử lý yêu cầu ngoại lệ sau khi đề tài đã khóa.
public static class TopicExceptionPolicy
{
    public const string KindLeaveGroup = "RutNhom";
    public const string KindWithdrawTopic = "RutDeTai";
    public const string KindChangeSupervisor = "DoiGVHD";
    public const string KindChangeMember = "DoiThanhVien";
    public const string KindChangeLeader = "DoiChuNhiem";
    public const string KindChangeTitle = "DoiTenDeTai";

    public const string LegacyLeaveGroup = "RoiNhom";
    public const string LegacyChangeMember = "ThayDoiThanhVien";

    public const string MemberActionAdd = "ThemThanhVien";
    public const string MemberActionRemove = "BoThanhVien";
    public const string MemberActionReplace = "ThayTheThanhVien";

    public static readonly string[] AllCanonicalKinds =
    [
        KindLeaveGroup,
        KindWithdrawTopic,
        KindChangeSupervisor,
        KindChangeMember,
        KindChangeLeader,
        KindChangeTitle
    ];

    public static readonly string[] StoredRequestTypes =
    [
        KindLeaveGroup,
        KindWithdrawTopic,
        KindChangeSupervisor,
        KindChangeMember,
        KindChangeLeader,
        KindChangeTitle,
        LegacyLeaveGroup,
        LegacyChangeMember
    ];

    public static string FormatRequestCode(int requestId) =>
        $"NL-{requestId:D3}";

    public static string NormalizeExceptionKind(string? rawKind)
    {
        var trimmed = rawKind?.Trim() ?? string.Empty;
        return trimmed switch
        {
            LegacyLeaveGroup => KindLeaveGroup,
            LegacyChangeMember => KindChangeMember,
            _ => trimmed
        };
    }

    public static bool IsValidExceptionKind(string? rawKind)
    {
        var normalized = NormalizeExceptionKind(rawKind);
        return AllCanonicalKinds.Contains(normalized, StringComparer.Ordinal);
    }

    public static bool IsValidMemberAction(string? action) =>
        action is MemberActionAdd or MemberActionRemove or MemberActionReplace;

    public static string GetExceptionKindLabel(string? rawKind) =>
        NormalizeExceptionKind(rawKind) switch
        {
            KindLeaveGroup => "Rút nhóm / Rời nhóm",
            KindWithdrawTopic => "Rút đề tài",
            KindChangeSupervisor => "Đổi giảng viên hướng dẫn (GVHD)",
            KindChangeMember => "Đổi thành viên nhóm",
            KindChangeLeader => "Đổi Chủ nhiệm đề tài (CNĐT)",
            KindChangeTitle => "Đổi tên & nội dung đề tài",
            _ => rawKind ?? "Yêu cầu ngoại lệ"
        };

    public static string GetUnlockScopeLabel(string? rawKind) =>
        NormalizeExceptionKind(rawKind) switch
        {
            KindLeaveGroup => "Mở khóa tạm Thành viên nhóm -> Cập nhật rời nhóm -> Khóa lại Nhóm & GVHD",
            KindWithdrawTopic => "Mở khóa tạm Đề tài -> Chuyển trạng thái Rút & Lưu trữ (không cấm đăng ký) -> Khóa hồ sơ",
            KindChangeSupervisor => "Mở khóa tạm Phân công GVHD -> Đổi GVHD -> Khóa lại Nhóm & GVHD",
            KindChangeMember => "Mở khóa tạm Thành phần nhóm -> Cập nhật thành viên -> Khóa lại Nhóm & GVHD",
            KindChangeLeader => "Mở khóa tạm Chủ nhiệm nhóm -> Chuyển quyền CNĐT -> Khóa lại Nhóm & GVHD",
            KindChangeTitle => "Mở khóa tạm Tên đề tài -> Tạo phiên bản mới & Cập nhật tên -> Khóa lại Đề tài",
            _ => "Mở khóa tạm thời có phạm vi -> Áp dụng thay đổi -> Khóa lại"
        };

    public static bool CanTopicAcceptException(string? topicStatus, bool lockedGroupAndSupervisor, bool archived) =>
        NckhManagement.Api.Models.Enums.TrangThaiDeTai.IsLocked(topicStatus) &&
        lockedGroupAndSupervisor &&
        !archived;

    public static bool CanActorSubmitException(
        VaiTroHeThong role,
        bool isGroupLeader,
        bool isGroupMember,
        bool isActiveSupervisor,
        string? rawKind)
    {
        var kind = NormalizeExceptionKind(rawKind);
        if (!IsValidExceptionKind(kind))
            return false;

        return role switch
        {
            VaiTroHeThong.SinhVien => kind == KindLeaveGroup
                ? isGroupLeader || isGroupMember
                : isGroupLeader,
            VaiTroHeThong.GiangVien => isActiveSupervisor,
            _ => false
        };
    }

    public static bool CanActorApproveOrReject(VaiTroHeThong role) =>
        role == VaiTroHeThong.Khoa;

    public static (bool Valid, string? Error) ValidateSupervisorConstraint(
        int currentSupervisorId,
        int newSupervisorId,
        int activeGuidedCount,
        int maxTopicsLimit,
        bool isReviewerForSameTopic)
    {
        if (newSupervisorId <= 0)
            return (false, "Vui lòng chọn giảng viên hướng dẫn (GVHD) mới hợp lệ.");
        if (newSupervisorId == currentSupervisorId)
            return (false, "GVHD mới phải khác với GVHD hiện tại của đề tài.");
        if (isReviewerForSameTopic)
            return (false, "GVHD mới không được đồng thời là Giảng viên phản biện (GVPB) của cùng đề tài.");
        if (maxTopicsLimit <= 0 || activeGuidedCount >= maxTopicsLimit)
            return (false, $"GVHD mới đã đạt giới hạn số đề tài hướng dẫn tối đa trong đợt ({activeGuidedCount}/{maxTopicsLimit}).");

        return (true, null);
    }

    public static (bool Valid, int NextCount, string? Error) ValidateMemberCountAfterChange(
        int currentJoinedCount,
        string? memberAction,
        int minMembers,
        int maxMembers)
    {
        var nextCount = memberAction switch
        {
            MemberActionAdd => currentJoinedCount + 1,
            MemberActionRemove or KindLeaveGroup => currentJoinedCount - 1,
            MemberActionReplace => currentJoinedCount,
            _ => -1
        };

        if (nextCount < 0)
            return (false, currentJoinedCount, "Hình thức thay đổi thành viên không hợp lệ.");

        if (nextCount < minMembers)
            return (false, nextCount, $"Số thành viên nhóm sau khi thay đổi ({nextCount}) nhỏ hơn mức tối thiểu quy định ({minMembers} thành viên).");

        if (nextCount > maxMembers)
            return (false, nextCount, $"Số thành viên nhóm sau khi thay đổi ({nextCount}) vượt quá mức tối đa quy định ({maxMembers} thành viên).");

        return (true, nextCount, null);
    }

    public static (
        string NextTopicStatus,
        bool TemporaryUnlockApplied,
        bool RelockGroupAndSupervisor,
        bool RelockTitle,
        bool ArchiveTopic,
        bool CreateAcademicBan) ResolvePostApprovalLockState(
        string? rawKind,
        bool previousLockGroupAndSupervisor,
        bool previousLockTitle,
        string? currentStatus = null)
    {
        var kind = NormalizeExceptionKind(rawKind);
        if (!IsValidExceptionKind(kind))
            throw new ArgumentOutOfRangeException(nameof(rawKind), rawKind, "Loại yêu cầu ngoại lệ không hợp lệ.");

        return kind switch
        {
            KindWithdrawTopic => (
                NextTopicStatus: NckhManagement.Api.Models.Enums.TrangThaiDeTai.Rut,
                TemporaryUnlockApplied: true,
                RelockGroupAndSupervisor: true,
                RelockTitle: true,
                ArchiveTopic: true,
                CreateAcademicBan: false),
            _ => (
                // Các loại còn lại giữ nguyên trạng thái hiện tại: đề tài có thể đang ở bất kỳ bước nào sau khi khóa
                // (nộp đề cương, phản biện, thực hiện...). Chỉ khi không biết trạng thái mới dùng ChoNopDeCuong.
                NextTopicStatus: currentStatus ?? NckhManagement.Api.Models.Enums.TrangThaiDeTai.ChoNopDeCuong,
                TemporaryUnlockApplied: true,
                RelockGroupAndSupervisor: true,
                RelockTitle: previousLockTitle,
                ArchiveTopic: false,
                CreateAcademicBan: false)
        };
    }
}
