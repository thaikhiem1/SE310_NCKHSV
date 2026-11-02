using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class VaiTroGiangVien
{
    public int MaVaiTro { get; set; }
    public int MaDeTai { get; set; }
    public int MaGiangVien { get; set; }
    public LoaiVaiTroGiangVien LoaiVaiTro { get; set; }
    public GiaiDoanPhanCong GiaiDoanPhanCong { get; set; }
    public int MaNguoiPhanCong { get; set; }
    public DateTimeOffset NgayPhanCong { get; set; }
    public DateTimeOffset? NgayKetThuc { get; set; }
    public string? LyDoThayDoi { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung GiangVien { get; set; } = null!;
    public NguoiDung NguoiPhanCong { get; set; } = null!;
}
