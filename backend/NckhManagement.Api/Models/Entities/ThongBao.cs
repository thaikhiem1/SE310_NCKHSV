using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class ThongBao
{
    public long MaThongBao { get; set; }
    public int MaNguoiDung { get; set; }
    public string LoaiThongBao { get; set; } = string.Empty;
    public KenhGuiThongBao KenhGui { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string? LoaiDoiTuong { get; set; }
    public long? MaDoiTuong { get; set; }
    public int? MaMoc { get; set; }
    public int? SoNgayTruocHan { get; set; }
    public DateTimeOffset? NgayNhac { get; set; }
    public TrangThaiGuiThongBao TrangThaiGui { get; set; }
    public bool DaDoc { get; set; }
    public DateTimeOffset? NgayGui { get; set; }
    public DateTimeOffset NgayTao { get; set; }
    public int? MaMau { get; set; }
    public string? MaSuKien { get; set; }
    public string? LoiGui { get; set; }
    public short SoLanThu { get; set; }

    public MauThongBao? MauThongBao { get; set; }
    public NguoiDung NguoiDung { get; set; } = null!;
    public MocThoiGian? MocThoiGian { get; set; }
}
