namespace NckhManagement.Api.Models.Entities;

public class TongHopDiem
{
    public int MaTongHop { get; set; }
    public int MaDeTai { get; set; }
    public int LanBaoVe { get; set; } = 1;
    public decimal? DiemGVHD { get; set; }
    public decimal? DiemGVPB { get; set; }
    public decimal? DiemHoiDong { get; set; }
    public decimal? DiemTong { get; set; }
    public string? XepLoai { get; set; }
    public string? KetLuanHD { get; set; }
    public string? KetQuaCuoi { get; set; }
    public string TrangThai { get; set; } = "Nhap";
    public int? MaNguoiCongBo { get; set; }
    public DateTimeOffset? NgayTinh { get; set; }
    public DateTimeOffset? NgayCongBo { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung? NguoiCongBo { get; set; }
    public ICollection<PhucKhao> PhucKhaos { get; set; } = new List<PhucKhao>();
}
