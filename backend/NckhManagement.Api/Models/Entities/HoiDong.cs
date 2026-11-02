namespace NckhManagement.Api.Models.Entities;

public class HoiDong
{
    public int MaHoiDong { get; set; }
    public int MaDot { get; set; }
    public string TenHoiDong { get; set; } = string.Empty;
    public string TrangThai { get; set; } = "Nhap";
    public int MaNguoiTao { get; set; }
    public DateTimeOffset NgayTao { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
    public NguoiDung NguoiTao { get; set; } = null!;
    public ICollection<ThanhVienHoiDong> ThanhVienHoiDongs { get; set; } = new List<ThanhVienHoiDong>();
    public ICollection<LichBaoVe> LichBaoVes { get; set; } = new List<LichBaoVe>();
}
