using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class PhanBienTaiLieu
{
    public int MaPhanBien { get; set; }
    public int MaTaiLieu { get; set; }
    public int MaNguoiPhanBien { get; set; }
    public BuocDuyetTaiLieu BuocDuyet { get; set; }
    public int SoVong { get; set; } = 1;
    public KetQuaPhanBienTaiLieu KetQua { get; set; }
    public string? NhanXet { get; set; }
    public DateTimeOffset ThoiGian { get; set; }

    public TaiLieu TaiLieu { get; set; } = null!;
    public NguoiDung NguoiPhanBien { get; set; } = null!;
}
