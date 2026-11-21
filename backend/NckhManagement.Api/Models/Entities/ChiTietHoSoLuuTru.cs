namespace NckhManagement.Api.Models.Entities;

public class ChiTietHoSoLuuTru
{
    public int MaHoSo { get; set; }
    public int MaTaiLieu { get; set; }
    public string LoaiHoSo { get; set; } = string.Empty;
    public bool BatBuoc { get; set; } = true;
    public string TrangThaiKiemTra { get; set; } = "ChoKiemTra";
    public string? GhiChu { get; set; }

    public HoSoLuuTru HoSoLuuTru { get; set; } = null!;
    public TaiLieu TaiLieu { get; set; } = null!;
}
