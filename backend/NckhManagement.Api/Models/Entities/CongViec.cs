using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class CongViec
{
    public int MaCongViec { get; set; }
    public int MaGiaiDoan { get; set; }
    public int? MaNguoiNhan { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public TrangThaiCongViec TrangThai { get; set; } = TrangThaiCongViec.CanLam;
    public DateTimeOffset? HanChot { get; set; }
    public bool DaXoa { get; set; }
    public int MaNguoiTao { get; set; }
    public DateTimeOffset NgayTao { get; set; }
    public DateTimeOffset NgayCapNhat { get; set; }

    public GiaiDoan GiaiDoan { get; set; } = null!;
    public NguoiDung? NguoiNhan { get; set; }
    public NguoiDung NguoiTao { get; set; } = null!;
}
