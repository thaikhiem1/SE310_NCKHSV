namespace NckhManagement.Api.Models.Entities;

public class PhienBanDeTai
{
    public int MaPhienBan { get; set; }
    public int MaDeTai { get; set; }
    public int SoPhienBan { get; set; }
    public string TenDeTai { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? MucTieu { get; set; }
    public int MaNguoiSua { get; set; }
    public string? LyDoSua { get; set; }
    public DateTimeOffset NgaySua { get; set; }
    public decimal? TyLeTrungLapCaoNhat { get; set; }
    public string? GiaiTrinhTrungLap { get; set; }
    public string? LyDoGVChapNhan { get; set; }
    public string? ChiTietTrungLap { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung NguoiSua { get; set; } = null!;
}
