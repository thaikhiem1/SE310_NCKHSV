using NckhManagement.Api.Models.Enums;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;

namespace NckhManagement.Api.Services.DefenseScheduling;

public static class DefenseSchedulingPolicies
{
    public const int ScheduleHistoryPageSize = 30;
    public const int DefenseRoomsPageSize = 10;
    public const int RoomSlotsPageSize = 20;

    public static IQueryable<T> Paginate<T>(IOrderedQueryable<T> orderedQuery, int page, int pageSize)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        if (pageSize < 1) throw new ArgumentOutOfRangeException(nameof(pageSize));
        return orderedQuery.Skip((page - 1) * pageSize).Take(pageSize);
    }

    public static IQueryable<T> ScheduleHistoryPage<T>(IOrderedQueryable<T> orderedHistory,
        int page)
    {
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        return orderedHistory.Skip((page - 1) * ScheduleHistoryPageSize)
            .Take(ScheduleHistoryPageSize);
    }

    public static IReadOnlyList<string> MissingCommitteePositions(int minimumMembers,
        IEnumerable<(int LecturerId, LoaiVaiTroHoiDong Role)> members)
    {
        var items = members.ToArray();
        var missing = new List<string>();
        var presidents = items.Count(x => x.Role == LoaiVaiTroHoiDong.ChuTich);
        var secretaries = items.Count(x => x.Role == LoaiVaiTroHoiDong.ThuKy);
        var commissioners = items.Count(x => x.Role == LoaiVaiTroHoiDong.UyVien);
        var minimumCommissioners = Math.Max(1, Math.Max(3, minimumMembers) - 2);
        if (presidents != 1) missing.Add(presidents == 0 ? "ChuTich" : "ChuTich (chỉ được 1)");
        if (secretaries != 1) missing.Add(secretaries == 0 ? "ThuKy" : "ThuKy (chỉ được 1)");
        if (commissioners < minimumCommissioners)
            missing.Add($"UyVien (còn thiếu {minimumCommissioners - commissioners})");
        if (items.GroupBy(x => x.LecturerId).Any(x => x.Count() > 1))
            missing.Add("GiangVienTrungViTri");
        return missing;
    }

    public sealed record RoomSlotCandidate(int MaPhong, string TenPhong, DateTimeOffset BatDau,
        DateTimeOffset KetThuc);

    public static IEnumerable<RoomSlotCandidate> EnumerateOneHourSlots(
        IEnumerable<RoomSlotCandidate> roomSlots)
    {
        var candidates = new List<RoomSlotCandidate>();
        foreach (var slot in roomSlots)
            for (var start = slot.BatDau; start.AddHours(1) <= slot.KetThuc; start = start.AddHours(1))
                candidates.Add(new(slot.MaPhong, slot.TenPhong, start, start.AddHours(1)));
        return candidates
            .DistinctBy(x => new { x.MaPhong, x.BatDau, x.KetThuc })
            .OrderBy(x => x.BatDau).ThenBy(x => x.MaPhong).ThenBy(x => x.KetThuc);
    }

    /// <summary>Chỉ đề tài còn <c>DuDieuKienBaoVe</c> và chưa hủy mới được tạo hoặc duyệt lịch bảo vệ.</summary>
    public static bool CanScheduleTopic(string? topicStatus, bool cancelled) =>
        !cancelled && topicStatus == TrangThaiDeTai.DuDieuKienBaoVe;

    /// <summary>
    /// Lịch còn "mở" (chưa hủy và chưa chốt điểm) thì chặn tạo lịch mới cho cùng đề tài. Lịch của lượt bảo vệ trước đã chốt điểm
    /// thì không chặn, để đề tài được bảo vệ lại.
    /// </summary>
    public static bool BlocksNewSchedule(string scheduleStatus, DateTimeOffset? scoresFinalizedAt) =>
        scheduleStatus != "DaHuy" && scoresFinalizedAt is null;

    public static bool HasExpectedVersion(int currentVersion, int requestedVersion) =>
        currentVersion == requestedVersion;
    public static bool CanDeleteSchedule(string status) => status == "DuKien";
    public static bool CanDeleteCommittee(bool hasActiveSchedule) => !hasActiveSchedule;
    public static bool CanApprove(IReadOnlyCollection<ScheduleConflictDto> conflicts) =>
        conflicts.Count == 0;
    public static bool CanApplyScheduleChange(IReadOnlyCollection<ScheduleConflictDto> conflicts) =>
        conflicts.Count == 0;
    public static bool CanRequestOrDecideScheduleChange(DateTimeOffset scheduleStart,
        DateTimeOffset now) => scheduleStart > now;

    public static bool IsOverlapping(DateTimeOffset start, DateTimeOffset end,
        DateTimeOffset otherStart, DateTimeOffset otherEnd) =>
        start < otherEnd && otherStart < end;

    public static bool IsLecturerOverlap(IEnumerable<int> involvedLecturers,
        IEnumerable<int> otherLecturers) =>
        involvedLecturers.Intersect(otherLecturers).Any();

    public static bool HasSupervisorConflict(IEnumerable<int> committeeMembers,
        IEnumerable<int> supervisors) => IsLecturerOverlap(committeeMembers, supervisors);

    public static bool HasRoomConflict(int? roomId, string roomName, int? otherRoomId,
        string otherRoomName) =>
        roomId.HasValue && otherRoomId.HasValue ? roomId == otherRoomId :
            string.Equals(roomName.Trim(), otherRoomName.Trim(), StringComparison.OrdinalIgnoreCase);
}
