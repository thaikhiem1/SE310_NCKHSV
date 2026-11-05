using System.ComponentModel.DataAnnotations;
using NckhManagement.Api.Models.DTOs.Registrations.Configuration;

namespace NckhManagement.Api.Models.DTOs.ConfigChangeRequests;

/// <summary>Admin gửi toàn bộ cấu hình mới; server so với cấu hình hiện tại để lấy phần thay đổi.</summary>
public sealed record CreateConfigChangeRequest(
    [param: Range(1, int.MaxValue)] int MaDot,
    [param: Required, MaxLength(2000)] string LyDo,
    [param: Required] RegistrationWizardRequest DuLieuMoi);

/// <summary>Duyệt: ghi chú tùy chọn. Từ chối: ghi chú bắt buộc (service kiểm tra).</summary>
public sealed record DecideConfigChangeRequest([param: MaxLength(2000)] string? GhiChu = null);

public sealed record ConfigChangeCreated(int MaYeuCau, DateTimeOffset NgayGui);

public sealed record ConfigChangeListItem(
    int MaYeuCau, int MaDot, string TenDot, string TenNguoiGui, string TrangThai,
    int SoTruongThayDoi, DateTimeOffset NgayGui);

/// Số yêu cầu theo từng trạng thái (không phụ thuộc bộ lọc trạng thái) cho các tab lọc
public sealed record ConfigChangeCounts(int ChoDuyet, int DaDuyet, int TuChoi, int TatCa);

public sealed record ConfigChangeList(
    List<ConfigChangeListItem> Items, int Total, int Page, int PageSize, ConfigChangeCounts SoLuong);

public sealed record ConfigChangeDetail(
    int MaYeuCau, int MaDot, string TenDot, string TenNguoiGui, string TrangThai, string LyDo,
    RegistrationWizardRequest CauHinhTruoc, RegistrationWizardRequest CauHinhDeXuat,
    List<string> TacDong, int PhienBanCoSo, DateTimeOffset NgayGui,
    DateTimeOffset? NgayDuyet, string? TenNguoiDuyet, string? GhiChuDuyet);
