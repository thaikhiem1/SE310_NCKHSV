namespace NckhManagement.Api.Models.Entities;

public class MocThoiGian
{
    public int MaMoc { get; set; }
    public int MaDot { get; set; }
    public string LoaiMoc { get; set; } = string.Empty;
    public string TenMoc { get; set; } = string.Empty;
    public DateTimeOffset HanChot { get; set; }
    public bool BatBuoc { get; set; }
    public DateTimeOffset? ThoiGianBatDau { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
    public ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
}
