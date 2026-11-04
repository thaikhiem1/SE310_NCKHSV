using System.ComponentModel.DataAnnotations;

namespace NckhManagement.Api.Models.DTOs.Requests;

public class NhatKyHeThongQuery
{
    public int? MaNguoiDung { get; set; }
    public int? MaDeTai { get; set; }
    public string? HanhDong { get; set; }
    public string? LoaiThucThe { get; set; }
    public long? MaThucThe { get; set; }
    public DateTimeOffset? TuNgay { get; set; }
    public DateTimeOffset? DenNgay { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
