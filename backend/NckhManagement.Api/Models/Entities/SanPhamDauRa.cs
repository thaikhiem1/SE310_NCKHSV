namespace NckhManagement.Api.Models.Entities;

public class SanPhamDauRa
{
    public int MaSanPham { get; set; }
    public int MaDeTai { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string LoaiSanPham { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public int? MaTaiLieu { get; set; }
    public DateTimeOffset NgayKhaiBao { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public TaiLieu? TaiLieu { get; set; }
}
