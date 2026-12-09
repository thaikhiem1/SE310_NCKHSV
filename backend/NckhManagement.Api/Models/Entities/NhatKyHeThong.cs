namespace NckhManagement.Api.Models.Entities;

public class NhatKyHeThong
{
    public long MaNhatKy { get; set; }
    public int? MaNguoiDung { get; set; }
    public int? MaDeTai { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string LoaiThucThe { get; set; } = string.Empty;
    public long? MaThucThe { get; set; }
    public string? GiaTriCu { get; set; }
    public string? GiaTriMoi { get; set; }
    public string? LyDo { get; set; }
    public string? DiaChiIP { get; set; }
    public DateTimeOffset ThoiGian { get; set; }

    public NguoiDung? NguoiDung { get; set; }
    public DeTai? DeTai { get; set; }
}
