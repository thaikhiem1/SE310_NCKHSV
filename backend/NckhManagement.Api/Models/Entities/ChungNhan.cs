namespace NckhManagement.Api.Models.Entities;

public class ChungNhan
{
    public int MaChungNhan { get; set; }
    public int MaDeTai { get; set; }
    public string SoHieu { get; set; } = string.Empty;
    public int MaNghiemThu { get; set; }
    public int? MaTaiLieu { get; set; }
    public DateTimeOffset NgayCap { get; set; }
    public int MaNguoiCap { get; set; }
    public string TrangThai { get; set; } = "DaCap";

    public DeTai DeTai { get; set; } = null!;
    public NghiemThu NghiemThu { get; set; } = null!;
    public TaiLieu? TaiLieu { get; set; }
    public NguoiDung NguoiCap { get; set; } = null!;
}
