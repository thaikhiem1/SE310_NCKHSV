using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class GiaiDoan
{
    public int MaGiaiDoan { get; set; }
    public int MaDeTai { get; set; }
    public string TenGiaiDoan { get; set; } = string.Empty;
    public LoaiGiaiDoan LoaiGiaiDoan { get; set; } = LoaiGiaiDoan.Sprint;
    public DateTimeOffset NgayBatDau { get; set; }
    public DateTimeOffset NgayKetThuc { get; set; }
    public int MaNguoiTao { get; set; }
    public DateTimeOffset NgayTao { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung NguoiTao { get; set; } = null!;
    public ICollection<CongViec> CongViecs { get; set; } = new List<CongViec>();
}
