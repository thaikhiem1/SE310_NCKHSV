using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class LichBaoVe
{
    public int MaLich { get; set; }
    public int MaHoiDong { get; set; }
    public int MaDeTai { get; set; }
    public int? MaPhong { get; set; }
    public int LanBaoVe { get; set; } = 1;
    public string PhongBaoVe { get; set; } = string.Empty;
    public DateTimeOffset ThoiGianBatDau { get; set; }
    public DateTimeOffset ThoiGianKetThuc { get; set; }
    public string TrangThai { get; set; } = "DuKien";
    public int PhienBan { get; set; } = 1;
    public KetLuanBaoVe? KetLuan { get; set; }
    public string? NoiDungCanChinhSua { get; set; }
    public DateTimeOffset? HanChinhSua { get; set; }
    public int? MaNguoiXacNhanChinhSua { get; set; }
    public DateTimeOffset? NgayXacNhanChinhSua { get; set; }
    public int? MaNguoiChotDiem { get; set; }
    public DateTimeOffset? NgayChotDiem { get; set; }

    public HoiDong HoiDong { get; set; } = null!;
    public DeTai DeTai { get; set; } = null!;
    public PhongBaoVe? Phong { get; set; }
    public NguoiDung? NguoiXacNhanChinhSua { get; set; }
    public NguoiDung? NguoiChotDiem { get; set; }
    public ICollection<YeuCau> YeuCaus { get; set; } = new List<YeuCau>();
    public ICollection<DiemDanhGia> DiemDanhGias { get; set; } = new List<DiemDanhGia>();
}
