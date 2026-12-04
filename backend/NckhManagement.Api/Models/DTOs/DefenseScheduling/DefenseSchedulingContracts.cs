using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.DTOs.DefenseScheduling;

public sealed record CommitteeMemberRequest(int MaGiangVien, string LoaiVaiTro);
public sealed record CreateCommitteeRequest(int MaDot, string TenHoiDong,
    List<CommitteeMemberRequest> ThanhVien);
public sealed record UpdateCommitteeRequest(string TenHoiDong,
    List<CommitteeMemberRequest> ThanhVien);
public sealed record CommitteeMemberDto(int MaGiangVien, string? MaSo, string HoTen, string VaiTro);
public sealed record CommitteeDto(int MaHoiDong, int MaDot, string TenHoiDong, string TrangThai,
    DateTimeOffset NgayTao, IReadOnlyList<CommitteeMemberDto> ThanhVien);
public sealed record CommitteeReadinessDto(int MaHoiDong, bool SanSang,
    IReadOnlyList<string> ViTriConThieu);

public sealed record ScheduleConflictDto(string Loai, int? MaGiangVien = null, int? MaPhong = null,
    int? MaLich = null, string ThongDiep = "", int? MaDeTai = null);
public sealed record SchedulePreviewResult(int? MaLich, bool HopLe,
    IReadOnlyList<ScheduleConflictDto> Errors);
public sealed record AutoDraftSchedulesRequest(int MaDot);
public sealed record AutoDraftSchedulesResult(IReadOnlyList<ScheduleDto> Created,
    IReadOnlyList<ScheduleConflictDto> Unresolved);
public sealed record CreateDraftScheduleRequest(int MaHoiDong, int MaDeTai, int? MaPhong,
    string? PhongBaoVe, DateTimeOffset ThoiGianBatDau, DateTimeOffset ThoiGianKetThuc);
public sealed record UpdateScheduleRequest(int PhienBan, int? MaPhong, string? PhongBaoVe,
    DateTimeOffset ThoiGianBatDau, DateTimeOffset ThoiGianKetThuc);
public sealed record ApproveSchedulesRequest(int MaDot);
/// <summary>Lịch dự kiến bị bỏ qua khi duyệt vì đề tài không còn đủ điều kiện (đã rút, hủy hoặc đổi trạng thái).</summary>
public sealed record SkippedScheduleDto(int MaLich, int MaDeTai, string TrangThaiDeTai, string LyDo);
public sealed record ApproveSchedulesResult(int Approved, IReadOnlyList<SkippedScheduleDto> Skipped);
public sealed record ScheduleDto(int MaLich, int MaHoiDong, string TenHoiDong, int MaDeTai,
    string TenDeTai, string TrangThaiDeTai, int? MaPhong, string PhongBaoVe,
    DateTimeOffset ThoiGianBatDau, DateTimeOffset ThoiGianKetThuc, int LanBaoVe,
    int PhienBan, string TrangThaiLich);
public sealed record ScheduleHistoryDto(long MaNhatKy, int? MaNguoiDung, string HanhDong,
    long? MaThucThe, string? GiaTriCu, string? GiaTriMoi, DateTimeOffset ThoiGian);
public sealed record ScheduleHistoryPageDto(IReadOnlyList<ScheduleHistoryDto> Items, int Total,
    int Page, int PageSize);

public sealed record CreateRoomRequest(string TenPhong, int? SucChua, string? GhiChu);
public sealed record UpdateRoomRequest(string TenPhong, int? SucChua, bool HoatDong, string? GhiChu);
public sealed record RoomDto(int MaPhong, string TenPhong, int? SucChua, bool HoatDong, string? GhiChu);
public sealed record PagedResultDto<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
public sealed record CreateRoomSlotRequest(int MaDot, int MaPhong, DateTimeOffset BatDau,
    DateTimeOffset KetThuc);
public sealed record RoomSlotDto(int MaKhung, int MaDot, int MaPhong, string TenPhong,
    DateTimeOffset BatDau, DateTimeOffset KetThuc);

public sealed record CreateAvailabilityRequest(int MaDot, DateTimeOffset BatDau,
    DateTimeOffset KetThuc, string? GhiChu);
public sealed record AvailabilityDto(int MaLichRanh, int MaGiangVien, string? MaSo,
    string? HoTen, int MaDot, DateTimeOffset BatDau, DateTimeOffset KetThuc, string? GhiChu);

public sealed record NotificationFailureDto(long MaThongBao, int MaNguoiDung, string HoTen,
    string TieuDe, short SoLanThu, string? LoiGui, DateTimeOffset NgayTao);
public sealed record ScheduleChangeProposal(string PhongBaoVe, int? MaPhong,
    DateTimeOffset ThoiGianBatDau, DateTimeOffset ThoiGianKetThuc);
public sealed record RequestScheduleChangeRequest(int MaLich, string LyDo, int? MaPhong,
    string? PhongBaoVe, DateTimeOffset ThoiGianBatDau, DateTimeOffset ThoiGianKetThuc);
public sealed record DecideScheduleChangeRequest(bool ChapNhan, string? GhiChu);

public sealed class ScheduleConflictException(IReadOnlyList<ScheduleConflictDto> conflicts,
    string message = "Lịch vi phạm một hoặc nhiều ràng buộc.") : Exception(message)
{
    public IReadOnlyList<ScheduleConflictDto> Conflicts { get; } = conflicts;
}
