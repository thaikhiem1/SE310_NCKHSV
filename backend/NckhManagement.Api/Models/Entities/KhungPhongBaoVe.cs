namespace NckhManagement.Api.Models.Entities;

public class KhungPhongBaoVe
{
    public int MaKhung { get; set; }
    public int MaDot { get; set; }
    public int MaPhong { get; set; }
    public DateTimeOffset BatDau { get; set; }
    public DateTimeOffset KetThuc { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
    public PhongBaoVe PhongBaoVe { get; set; } = null!;
}
