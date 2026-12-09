namespace NckhManagement.Api.Models.DTOs.Topics;

/// <summary>GiaiTrinh chỉ cần khi đề tài trùng lặp ở mức cảnh báo với đề tài khác.</summary>
public sealed record CreateTopicRequest(
    int MaDot, string? TenDeTai, string? MoTa, string? MucTieu, string? GiaiTrinh = null);

public sealed record UpdateTopicRequest(string? TenDeTai, string? MoTa, string? MucTieu, string? GiaiTrinh = null);

public static class TrangThaiNhomLoc
{
    public const string ChuaCoNhom = "ChuaCoNhom";
    public const string DaCoNhom = "DaCoNhom";
}

/// <summary>Bộ lọc danh sách của giảng viên; mọi tiêu chí đều tùy chọn.</summary>
public sealed record MyTopicsQuery(
    int? MaDot = null, string? Keyword = null, string? TrangThai = null,
    bool? DaHuy = null, bool? CoNhom = null, int Page = 1, int PageSize = 20);

/// <summary>Bộ lọc danh mục cho sinh viên; TrangThai là ChuaCoNhom hoặc DaCoNhom.</summary>
public sealed record TopicCatalogueQuery(
    int? MaDot = null, int? MaGiangVien = null, string? Keyword = null,
    string? TrangThai = null, int Page = 1, int PageSize = 20);

public sealed record TopicSupervisor(int Ma, string HoTen);

public sealed record TopicPeriodOption(
    int MaDot, string TenDot, bool DangKichHoat, DateTimeOffset? DangKyMo = null, DateTimeOffset? DangKyHan = null);

public sealed record TopicListItem(
    int MaDeTai, int MaDot, string TenDeTai, TopicSupervisor? GiangVien,
    string TrangThai, bool DaHuy, bool CoNhom, TopicSupervisor? NguoiDeXuat);

public sealed record TopicDetail(
    int MaDeTai, int MaDot, string TenDeTai, TopicSupervisor? GiangVien,
    string TrangThai, bool DaHuy, bool CoNhom,
    string? MoTa, string? MucTieu, DateTimeOffset NgayTao, DateTimeOffset NgayCapNhat,
    TopicSupervisor? NguoiDeXuat);
