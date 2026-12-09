namespace NckhManagement.Api.Models.Entities;

public class PhienDangNhap
{
    public Guid MaPhien { get; set; }
    public int MaNguoiDung { get; set; }
    public DateTimeOffset ThoiGianTao { get; set; }
    public DateTimeOffset ThoiGianHetHan { get; set; }
    public DateTimeOffset? ThoiGianThuHoi { get; set; }
    public string? DiaChiIP { get; set; }
    public string? UserAgent { get; set; }

    public NguoiDung NguoiDung { get; set; } = null!;
}
