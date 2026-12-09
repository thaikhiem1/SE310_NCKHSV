using NckhManagement.Api.Models.Enums;
using System.Text.Json;

namespace NckhManagement.Api.Services.GroupResearch;

// Pure UC-07/11/12/13 rules shared by HTTP workflows and unit tests.
public static class GroupResearchPolicy
{
    public const string FacultyApprove = "Duyet";
    public const string FacultyRequestRevision = "YeuCauSua";
    public const string FacultyReject = "TuChoi";

    // The request payload is stored as jsonb; compare the group ID structurally, not using SQL LIKE.
    public static bool RequestReferencesGroup(string? payload, int groupId)
    {
        if (string.IsNullOrWhiteSpace(payload)) return false;
        try
        {
            using var document = JsonDocument.Parse(payload);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("maNhom", out var value) &&
                value.ValueKind == JsonValueKind.Number &&
                value.TryGetInt32(out var targetId) && targetId == groupId;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static bool MembersValid(int joined, int min, int max) =>
        min >= 1 && max >= min && joined >= min && joined <= max;

    public static bool SupervisorHasCapacity(int approved, int pending, int limit) =>
        limit > 0 && approved >= 0 && pending >= 0 && approved + pending < limit;

    // One pending request is converted to an accepted assignment atomically.
    public static bool SupervisorCanApprove(int approved, int pending, int limit) =>
        limit > 0 && pending >= 1 && approved >= 0 && approved + pending <= limit;

    public static bool NeedsDecisionReason(bool accept, decimal similarity, decimal warningThreshold) =>
        !accept || similarity >= warningThreshold;

    public static bool IsValidFacultyDecision(string? decision) =>
        decision is FacultyApprove or FacultyRequestRevision or FacultyReject;

    public static bool FacultyDecisionNeedsReason(string? decision) =>
        decision is FacultyRequestRevision or FacultyReject;

    public static bool CanFacultyDecide(string? currentStatus, string? decision = FacultyApprove) =>
        decision switch
        {
            FacultyApprove or FacultyRequestRevision => currentStatus is TrangThaiDeTai.ChoKhoa,
            FacultyReject => currentStatus is TrangThaiDeTai.ChoKhoa or TrangThaiDeTai.CanSuaDeXuat,
            _ => false
        };

    public static bool CanReviseProposal(string? source, string? currentStatus) =>
        (source == "SV_DeXuat" && currentStatus is TrangThaiDeTai.NhapDeXuat or TrangThaiDeTai.CanSuaDeXuat) ||
        (source == "GV_DeXuat" && currentStatus == TrangThaiDeTai.CanSuaDeXuat);

    /// <summary>Nhóm được gỡ khỏi đề tài để chọn hướng khác: đề tài đã kết thúc, hoặc bản nháp của SV (sau khi GVHD từ chối).</summary>
    public static bool CanReleaseTopic(string? source, string? currentStatus) =>
        currentStatus is TrangThaiDeTai.BiTuChoi or TrangThaiDeTai.Rut or TrangThaiDeTai.DeCuongKhongDat ||
        (source == "SV_DeXuat" && currentStatus == TrangThaiDeTai.NhapDeXuat);

    public static bool CanResubmitToFaculty(string? currentStatus) =>
        currentStatus == TrangThaiDeTai.CanSuaDeXuat;

    public static (string NextStatus, bool LockGroupAndSupervisor, bool LockTopicTitle, bool ArchiveRejected) ResolveFacultyDecisionOutcome(string decision) =>
        decision switch
        {
            FacultyApprove => (TrangThaiDeTai.ChoNopDeCuong, true, false, false),
            FacultyRequestRevision => (TrangThaiDeTai.CanSuaDeXuat, false, false, false),
            FacultyReject => (TrangThaiDeTai.BiTuChoi, false, false, true),
            _ => throw new ArgumentOutOfRangeException(nameof(decision))
        };
}
