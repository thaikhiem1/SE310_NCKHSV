using NckhManagement.Api.Models.DTOs.GroupResearch;
using NckhManagement.Api.Models.DTOs.TopicApprovals;

namespace NckhManagement.Api.Models.DTOs.TopicExceptions;

public sealed record CreateTopicExceptionRequest(
    int MaDeTai,
    string LoaiNgoaiLe,
    string LyDo,
    int? MaGVHDMoi = null,
    string? LoaiThayDoiThanhVien = null,
    int? MaSinhVienCu = null,
    int? MaSinhVienMoi = null,
    string? MaSoSinhVienMoi = null,
    int? MaChuNhiemMoi = null,
    string? TenDeTaiMoi = null,
    string? MoTaMoi = null,
    string? MucTieuMoi = null,
    string? GiaiTrinhTrungLap = null);

public sealed record CreateWithdrawalExceptionRequest(
    string LoaiRut,
    string LyDo,
    int? MaSinhVien = null);

public sealed record ApproveTopicExceptionRequest(string? GhiChu);

public sealed record RejectTopicExceptionRequest(string LyDo);

public sealed record TopicExceptionComparisonField(
    string Truong,
    string NhanHienThi,
    string GiaTriTruoc,
    string GiaTriSau);

public sealed record TopicExceptionView(
    int MaYeuCau,
    string MaYeuCauHienThi,
    int MaDot,
    string TenDot,
    int MaDeTai,
    string MaDeTaiHienThi,
    string TenDeTai,
    string TrangThaiDeTai,
    int MaNhom,
    int MaTruongNhom,
    string TenTruongNhom,
    int MaGVHD,
    string TenGVHD,
    string LoaiNgoaiLe,
    string TenLoaiNgoaiLe,
    string PhamViMoKhoa,
    int MaNguoiGui,
    string TenNguoiGui,
    string MaSoNguoiGui,
    string VaiTroNguoiGui,
    string LyDo,
    string TrangThai,
    string TomTatTruoc,
    string TomTatSau,
    string? GiaTriTruocJson,
    string? GiaTriSauJson,
    TopicExceptionComparisonField[] SoSanhTruocSau,
    bool KhoaNhomVaGVHD,
    bool KhoaTenDeTai,
    bool DaMoKhoaTamThoi,
    bool DaKhoaLaiSauDuyet,
    bool KhongPhatSinhLenhCam,
    int? MaNguoiDuyet,
    string? TenNguoiDuyet,
    string? GhiChuDuyet,
    DateTimeOffset NgayGui,
    DateTimeOffset? NgayDuyet);

public sealed record TopicExceptionDetailView(
    TopicExceptionView YeuCau,
    FacultyTopicSummaryView DeTai,
    GroupView Nhom,
    TopicHistoryView[] LichSuNhatKy);

public sealed record EligibleExceptionTopicView(
    int MaDeTai,
    string MaDeTaiHienThi,
    int MaDot,
    string TenDot,
    int MaNhom,
    int MaTruongNhom,
    string TenTruongNhom,
    string TenDeTai,
    string? MoTa,
    string? MucTieu,
    string TrangThai,
    int MaGVHD,
    string TenGVHD,
    bool KhoaNhomVaGVHD,
    bool KhoaTenDeTai,
    bool LaTruongNhom,
    bool LaGVHD,
    GroupMemberView[] ThanhVien,
    SupervisorCapacityView[] GiangVienHuongDan);
