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

    /// <summary>Milestone cha của sprint. Chỉ sprint có cha; sprint lẻ và milestone thì null.</summary>
    public int? MaGiaiDoanCha { get; set; }
    /// <summary>Sprint: ChuaBatDau, DangChay, DaKetThuc. Milestone: Mo, DaChot (xem <see cref="TrangThaiGiaiDoan"/>).</summary>
    public string TrangThai { get; set; } = TrangThaiGiaiDoan.ChuaBatDau;
    public bool DaXoa { get; set; }
    public DateTimeOffset? NgayXoa { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung NguoiTao { get; set; } = null!;
    public GiaiDoan? GiaiDoanCha { get; set; }
    public ICollection<GiaiDoan> GiaiDoansCon { get; set; } = new List<GiaiDoan>();
    public ICollection<CongViec> CongViecs { get; set; } = new List<CongViec>();
}
