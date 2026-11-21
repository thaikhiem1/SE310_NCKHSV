using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class NghiemThu
{
    public int MaNghiemThu { get; set; }
    public int MaDeTai { get; set; }
    public int LanNghiemThu { get; set; } = 1;
    public KetQuaNghiemThu KetQua { get; set; }
    public int? MaNguoiDanhGia { get; set; }
    public string? LyDoKhongDat { get; set; }
    public NguyenNhanKhongDat? NguyenNhanKhongDat { get; set; }
    public string? NhanXet { get; set; }
    public int? MaBienBan { get; set; }
    public DateTimeOffset NgayDanhGia { get; set; }
    public DateTimeOffset? NgayChot { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung? NguoiDanhGia { get; set; }
    public TaiLieu? BienBan { get; set; }
    public ICollection<ChungNhan> ChungNhans { get; set; } = new List<ChungNhan>();
}
