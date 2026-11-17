using System.ComponentModel.DataAnnotations;

namespace NckhManagement.Api.Models.DTOs.GroupResearch;

// Task-specific contracts; never trust a user id supplied by the browser for authorization.
public sealed record CreateGroupRequest([param: Range(1, int.MaxValue)] int MaDot);
public sealed record InviteMemberRequest([param: Range(1, int.MaxValue)] int MaSinhVien);
public sealed record EligibilityRequest([param: Range(1, int.MaxValue)] int MaSinhVien);
public sealed record ChangeMemberRequest(
    [param: Required, MaxLength(40)] string LoaiThayDoi,
    [param: Range(1, int.MaxValue)] int MaSinhVien,
    [param: Required, MaxLength(2000)] string LyDo);
public sealed record LeaveGroupRequest([param: Required, MaxLength(2000)] string LyDo);
public sealed record PostedTopicView(int MaDeTai, int MaDot, string TenDeTai, string? MoTa,
    string? MucTieu, int MaGiangVien, string TenGiangVien);
public sealed record RegisterPostedTopicRequest([param: Range(1, int.MaxValue)] int MaNhom);
public sealed record CreateProposalRequest(
    [param: Range(1, int.MaxValue)] int MaNhom,
    [param: Required, MaxLength(300)] string TenDeTai,
    [param: MaxLength(5000)] string? MoTa,
    [param: MaxLength(5000)] string? MucTieu);
public sealed record ReviseProposalRequest(
    [param: Required, MaxLength(300)] string TenDeTai,
    [param: MaxLength(5000)] string? MoTa,
    [param: MaxLength(5000)] string? MucTieu,
    [param: MaxLength(2000)] string? LyDoSua);
public sealed record SubmitProposalRequest([param: Range(1, int.MaxValue)] int MaGVHD,
    [param: MaxLength(2000)] string? GiaiTrinhTrungLap);
public sealed record SupervisorDecisionRequest(bool ChapNhan,
    [param: MaxLength(2000)] string? LyDo);
public sealed record FacultyDecisionRequest(
    [param: Required, MaxLength(30)] string KetQua,
    [param: MaxLength(2000)] string? LyDo);
public sealed record FacultyBatchApproveRequest(
    [param: Required, MinLength(1)] int[] MaDeTais,
    [param: MaxLength(2000)] string? GhiChu);
public sealed record ResubmitProposalRequest(
    [param: Required, MaxLength(300)] string TenDeTai,
    [param: MaxLength(5000)] string? MoTa,
    [param: MaxLength(5000)] string? MucTieu,
    [param: MaxLength(2000)] string? LyDoSua,
    [param: MaxLength(2000)] string? GiaiTrinhTrungLap);

public sealed record StudentChoice(int MaNguoiDung, string MaSo, string HoTen);
public sealed record StudentEligibilityResult(int MaSinhVien, bool HopLe, int? SoTinChi,
    int TinChiYeuCau, string NguonHocVu, string[] Loi);
public sealed record GroupMemberView(int MaThanhVien, int MaSinhVien, string HoTen,
    string MaSo, string TrangThai, DateTimeOffset NgayMoi, DateTimeOffset? NgayThamGia);
/// <param name="DangKyMo">Thời điểm mở mốc đăng ký đề tài (null nếu đợt chưa có mốc).</param>
/// <param name="DangKyHan">Hạn chót mốc đăng ký đề tài.</param>
public sealed record RoundChoice(
    int MaDot, string TenDot, DateTimeOffset NgayBatDau, DateTimeOffset NgayKetThuc,
    DateTimeOffset? DangKyMo = null, DateTimeOffset? DangKyHan = null);
public sealed record GroupView(int MaNhom, int MaDot, string TenDot, int MaTruongNhom,
    string TenTruongNhom, int? MaDeTai, bool DaXoa, int SoThanhVien, int ToiThieu,
    int ToiDa, GroupMemberView[] ThanhVien);
public sealed record InvitationView(int MaThanhVien, int MaNhom, int MaDot, string TenDot,
    string NguoiMoi, DateTimeOffset NgayMoi, string TrangThai);
public sealed record SupervisorCapacityView(int MaGiangVien, string HoTen, int MaDot,
    int GioiHan, int DaNhan, int DangChoDuyet, int ConLai);
public sealed record ProposalView(int MaDeTai, int MaNhom, int MaDot, string NguonDeXuat, string TenDeTai,
    string? MoTa, string? MucTieu, string TrangThai, int MaGVHD, string TenGVHD,
    int? MaYeuCau, DateTimeOffset NgayTao,
    bool KhoaNhomVaGVHD = false, bool KhoaTenDeTai = false, bool DaLuuTru = false,
    int SoPhienBan = 1, decimal? TyLeTrungLapCaoNhat = null, string? GiaiTrinhTrungLap = null,
    string? LyDoGVChapNhan = null, string? GhiChuXetDuyet = null);
public sealed record ProposalVersionView(int MaPhienBan, int MaDeTai, int SoPhienBan, string TenDeTai,
    string? MoTa, string? MucTieu, int MaNguoiSua, string TenNguoiSua, string? LyDoSua,
    DateTimeOffset NgaySua, decimal? TyLeTrungLapCaoNhat, string? GiaiTrinhTrungLap, string? LyDoGVChapNhan);
public sealed record TopicHistoryView(DateTimeOffset ThoiGian, string HanhDong, string? LyDo,
    string? GiaTriCu, string? GiaTriMoi, string? NguoiThucHien = null);

public sealed record InviteStudentCodeRequest(string MaSo);
