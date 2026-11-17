namespace NckhManagement.Api.Services.GroupResearch;

/// <summary>
/// Cách đếm thành viên nhóm duy nhất cho toàn hệ thống. Thuần logic, không dùng cơ sở dữ liệu.
/// Thành viên hợp lệ = những sinh viên có dòng "Đã tham gia" cộng chủ nhiệm, mỗi người tính một lần.
/// Ví dụ chủ nhiệm cùng 2 người đã tham gia là 3 thành viên, kể cả khi dữ liệu cũ thiếu dòng thành viên của chủ nhiệm.
/// Lời mời chờ xác nhận, đã từ chối, đã rời nhóm không được tính.
/// </summary>
public static class GroupMembership
{
    /// <summary>Danh sách mã sinh viên hợp lệ của nhóm (chủ nhiệm cộng người đã tham gia, không trùng).</summary>
    public static IReadOnlyList<int> ValidMemberIds(int leaderId, IEnumerable<int> joinedMemberIds) =>
        joinedMemberIds.Append(leaderId).Distinct().ToList();

    /// <summary>Số thành viên hợp lệ của nhóm.</summary>
    public static int Count(int leaderId, IEnumerable<int> joinedMemberIds) =>
        ValidMemberIds(leaderId, joinedMemberIds).Count;

    /// <summary>Số thành viên có nằm trong khoảng tối thiểu đến tối đa của đợt không.</summary>
    public static bool IsWithinRange(int count, int minimum, int maximum) =>
        minimum >= 1 && maximum >= minimum && count >= minimum && count <= maximum;
}
