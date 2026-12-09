using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class ThanhVienHoiDong
{
    public int MaHoiDong { get; set; }
    public int MaGiangVien { get; set; }
    public LoaiVaiTroHoiDong LoaiVaiTro { get; set; }

    public HoiDong HoiDong { get; set; } = null!;
    public NguoiDung GiangVien { get; set; } = null!;
}
