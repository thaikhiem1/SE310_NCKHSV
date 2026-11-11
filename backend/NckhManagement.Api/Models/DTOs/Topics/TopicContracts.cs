namespace NckhManagement.Api.Models.DTOs.Topics;

public sealed record CreateTopicRequest(int MaDot, string? TenDeTai, string? MoTa, string? MucTieu);

public sealed record UpdateTopicRequest(string? TenDeTai, string? MoTa, string? MucTieu);

public static class TrangThaiNhomLoc
{
    public const string ChuaCoNhom = "ChuaCoNhom";
    public const string DaCoNhom = "DaCoNhom";
}

/// <summary>Bộ lọc danh sách của giảng viên; mọi tiêu chí đều tùy chọn.</summary>
public sealed record MyTopicsQuery(
    int? MaDot = null, string? Keyword = null, string? TrangThaiDuyet = null,
    bool? DaHuy = null, bool? CoNhom = null, int Page = 1, int PageSize = 20);

/// <summary>Bộ lọc danh mục cho sinh viên; TrangThai là ChuaCoNhom hoặc DaCoNhom.</summary>
public sealed record TopicCatalogueQuery(
    int? MaDot = null, int? MaGiangVien = null, string? Keyword = null,
    string? TrangThai = null, int Page = 1, int PageSize = 20);

public sealed record TopicSupervisor(int Ma, string HoTen);

public sealed record TopicPeriodOption(int MaDot, string TenDot, bool DangKichHoat);

public sealed record TopicListItem(
    int MaDeTai, int MaDot, string TenDeTai, TopicSupervisor? GiangVien,
    string TrangThaiDuyet, bool DaHuy, bool CoNhom);

public sealed record TopicDetail(
    int MaDeTai, int MaDot, string TenDeTai, TopicSupervisor? GiangVien,
    string TrangThaiDuyet, bool DaHuy, bool CoNhom,
    string? MoTa, string? MucTieu, DateTimeOffset NgayTao, DateTimeOffset NgayCapNhat);
