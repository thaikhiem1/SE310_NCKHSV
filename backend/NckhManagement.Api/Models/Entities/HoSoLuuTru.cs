namespace NckhManagement.Api.Models.Entities;

public class HoSoLuuTru
{
    public int MaHoSo { get; set; }
    public int MaDeTai { get; set; }
    public int LanNop { get; set; } = 1;
    public string TrangThai { get; set; } = "ChoNop";
    public DateTimeOffset HanNop { get; set; }
    public int SoLanGiaHan { get; set; }
    public DateTimeOffset? HanNopMoi { get; set; }
    public int? MaNguoiXacNhanGVHD { get; set; }
    public DateTimeOffset? NgayXacNhanGVHD { get; set; }
    public int? MaNguoiKiemTraKhoa { get; set; }
    public DateTimeOffset? NgayKiemTraKhoa { get; set; }
    public string? TomTatKetQua { get; set; }
    public string? GhiChu { get; set; }
    public DateTimeOffset NgayTao { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung? NguoiXacNhanGVHD { get; set; }
    public NguoiDung? NguoiKiemTraKhoa { get; set; }
    public ICollection<ChiTietHoSoLuuTru> ChiTietHoSos { get; set; } = new List<ChiTietHoSoLuuTru>();
}
