using NckhManagement.Api.Models.DTOs.GroupResearch;

namespace NckhManagement.Api.Models.DTOs.TopicApprovals;

public sealed record FacultyApproveTopicRequest(string? GhiChu);

public sealed record FacultyReasonRequest(string LyDo);

public sealed record FacultyTopicDecisionRequest(string KetQua, string? LyDo);

public sealed record FacultyTopicBatchApproveRequest(int[] MaDeTais, string? GhiChu);

public sealed record TopicWorkspaceView(
    bool DaKhoiTaoTaiLieu,
    bool DaKhoiTaoBinhLuan,
    int SoTaiLieu,
    int SoBinhLuan,
    string? DuongDanKhongGian,
    DateTimeOffset? NgayKhoiTao);

public sealed record FacultyTopicSummaryView(
    int MaDeTai,
    string MaDeTaiHienThi,
    int MaDot,
    string TenDot,
    int MaNhom,
    int MaTruongNhom,
    string TenTruongNhom,
    int SoThanhVien,
    string NguonDeXuat,
    string TenDeTai,
    string? MoTa,
    string? MucTieu,
    string TrangThai,
    int MaGVHD,
    string TenGVHD,
    bool KhoaNhomVaGVHD,
    bool KhoaTenDeTai,
    bool DaLuuTru,
    DateTimeOffset? NgayLuuTru,
    int SoPhienBan,
    decimal? TyLeTrungLapCaoNhat,
    string? GiaiTrinhTrungLap,
    string? LyDoGVChapNhan,
    string? GhiChuXetDuyet,
    bool DaKhoiTaoTaiLieu,
    bool DaKhoiTaoBinhLuan,
    DateTimeOffset NgayTao,
    DateTimeOffset NgayCapNhat);

public sealed record FacultyTopicDetailView(
    FacultyTopicSummaryView DeTai,
    GroupView Nhom,
    SupervisorCapacityView? TaiGVHD,
    TopicWorkspaceView KhongGianLamViec,
    ProposalVersionView[] PhienBan,
    TopicHistoryView[] LichSuXetDuyet);

public sealed record FacultyBatchApproveItemResult(
    int MaDeTai,
    string MaDeTaiHienThi,
    string TenDeTai,
    int MaNhom,
    bool ThanhCong,
    string TrangThai,
    bool KhoaNhomVaGVHD,
    bool KhoaTenDeTai,
    bool DaKhoiTaoTaiLieu,
    bool DaKhoiTaoBinhLuan,
    string ThongDiep);

public sealed record FacultyBatchApproveResponse(
    int TongSo,
    int SoThanhCong,
    int SoThatBai,
    FacultyBatchApproveItemResult[] KetQua);
