namespace NckhManagement.Api.Models.Entities;

public class LichRanhGiangVien
{
    public int MaLichRanh { get; set; }
    public int MaGiangVien { get; set; }
    public int MaDot { get; set; }
    public DateTimeOffset BatDau { get; set; }
    public DateTimeOffset KetThuc { get; set; }
    public string? GhiChu { get; set; }

    public NguoiDung GiangVien { get; set; } = null!;
    public DotDangKy DotDangKy { get; set; } = null!;
}
