using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Data;
using NckhManagement.Api.Models.DTOs.DefenseScheduling;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Services.DefenseScheduling;

public sealed class ScheduleConstraintChecker(AppDbContext db)
{
    public static bool Overlaps(DateTimeOffset start, DateTimeOffset end,
        DateTimeOffset otherStart, DateTimeOffset otherEnd) =>
        DefenseSchedulingPolicies.IsOverlapping(start, end, otherStart, otherEnd);

    public async Task<IReadOnlyList<ScheduleConflictDto>> CheckAsync(int councilId, int topicId,
        int? roomId, string roomName, DateTimeOffset start, DateTimeOffset end, int roundId,
        int? excludeScheduleId, CancellationToken ct) =>
        await CheckAsync(councilId, topicId, roomId, roomName, start, end, roundId,
            excludeScheduleId, null, ct);

    public async Task<IReadOnlyList<ScheduleConflictDto>> CheckAsync(int councilId, int topicId,
        int? roomId, string roomName, DateTimeOffset start, DateTimeOffset end, int roundId,
        int? excludeScheduleId, IReadOnlyCollection<int>? proposedCouncilMembers, CancellationToken ct)
    {
        var conflicts = new List<ScheduleConflictDto>();
        var councilMembers = proposedCouncilMembers?.ToArray() ??
            await db.ThanhVienHoiDongs.AsNoTracking()
                .Where(x => x.MaHoiDong == councilId).Select(x => x.MaGiangVien).ToArrayAsync(ct);
        var supervisors = await db.VaiTroGiangViens.AsNoTracking()
            .Where(x => x.MaDeTai == topicId && x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD &&
                x.NgayKetThuc == null).Select(x => x.MaGiangVien).ToArrayAsync(ct);
        foreach (var supervisor in supervisors.Intersect(councilMembers))
            conflicts.Add(new("GVHD_HOIDONG", supervisor, roomId, excludeScheduleId,
                "GVHD của đề tài không được tham gia Hội đồng bảo vệ.", topicId));

        var overlaps = await db.LichBaoVes.AsNoTracking().Where(x => x.TrangThai != "DaHuy" &&
                x.ThoiGianBatDau < end && start < x.ThoiGianKetThuc &&
                (!excludeScheduleId.HasValue || x.MaLich != excludeScheduleId))
            .Select(x => new { x.MaLich, x.MaHoiDong, x.MaDeTai, x.MaPhong,
                x.PhongBaoVe, x.ThoiGianBatDau, x.ThoiGianKetThuc }).ToListAsync(ct);

        var involved = councilMembers.Concat(supervisors).Distinct().ToArray();
        foreach (var overlap in overlaps)
        {
            var sameRoom = DefenseSchedulingPolicies.HasRoomConflict(
                roomId, roomName, overlap.MaPhong, overlap.PhongBaoVe);
            if (sameRoom)
                conflicts.Add(new("PHONG_TRUNG_GIO", null, roomId ?? overlap.MaPhong, overlap.MaLich,
                    "Phòng bảo vệ đã có lịch trùng khung giờ.", topicId));

            var otherMembers = overlap.MaHoiDong == councilId && proposedCouncilMembers is not null
                ? proposedCouncilMembers.ToList()
                : await db.ThanhVienHoiDongs.AsNoTracking()
                    .Where(x => x.MaHoiDong == overlap.MaHoiDong)
                    .Select(x => x.MaGiangVien).ToListAsync(ct);
            var otherSupervisors = await db.VaiTroGiangViens.AsNoTracking()
                .Where(x => x.MaDeTai == overlap.MaDeTai &&
                    x.LoaiVaiTro == LoaiVaiTroGiangVien.GVHD && x.NgayKetThuc == null)
                .Select(x => x.MaGiangVien).ToListAsync(ct);
            foreach (var lecturer in involved.Intersect(otherMembers.Concat(otherSupervisors)))
                conflicts.Add(new("GV_TRUNG_GIO", lecturer, null, overlap.MaLich,
                    "Giảng viên đã tham gia lịch bảo vệ khác trong cùng khung giờ.", topicId));
        }

        if (roomId.HasValue)
        {
            var room = await db.PhongBaoVes.AsNoTracking()
                .SingleOrDefaultAsync(x => x.MaPhong == roomId, ct);
            if (room is null || !room.HoatDong)
                conflicts.Add(new("THIEU_VI_TRI", null, roomId, excludeScheduleId,
                    "Phòng không tồn tại hoặc đã ngừng hoạt động.", topicId));
            else if (!await db.KhungPhongBaoVes.AsNoTracking().AnyAsync(x =>
                         x.MaDot == roundId && x.MaPhong == roomId && x.BatDau <= start && x.KetThuc >= end, ct))
                conflicts.Add(new("THIEU_VI_TRI", null, roomId, excludeScheduleId,
                    "Phòng chưa được khai báo sẵn sàng cho toàn bộ khung giờ.", topicId));
        }
        else
        {
            var room = await db.PhongBaoVes.AsNoTracking().SingleOrDefaultAsync(x =>
                x.TenPhong.ToLower() == roomName.Trim().ToLower(), ct);
            if (room is null || !room.HoatDong)
                conflicts.Add(new("THIEU_VI_TRI", null, null, excludeScheduleId,
                    "Không tìm thấy phòng đang hoạt động với tên đã chọn.", topicId));
            else if (!await db.KhungPhongBaoVes.AsNoTracking().AnyAsync(x =>
                         x.MaDot == roundId && x.MaPhong == room.MaPhong &&
                         x.BatDau <= start && x.KetThuc >= end, ct))
                conflicts.Add(new("THIEU_VI_TRI", null, room.MaPhong, excludeScheduleId,
                    "Phòng chưa được khai báo sẵn sàng cho toàn bộ khung giờ.", topicId));
        }

        foreach (var member in councilMembers.Concat(supervisors).Distinct())
        {
            var available = await db.LichRanhGiangViens.AsNoTracking().AnyAsync(x =>
                x.MaDot == roundId && x.MaGiangVien == member &&
                x.BatDau <= start && x.KetThuc >= end, ct);
            if (!available)
                conflicts.Add(new("THIEU_GV_RANH", member, roomId, excludeScheduleId,
                    "Thành viên Hội đồng hoặc GVHD chưa khai báo rảnh trong toàn bộ khung giờ.",
                    topicId));
        }

        return conflicts.GroupBy(x => new { x.Loai, x.MaGiangVien, x.MaPhong, x.MaLich,
                x.ThongDiep, x.MaDeTai })
            .Select(x => x.First()).ToArray();
    }
}
