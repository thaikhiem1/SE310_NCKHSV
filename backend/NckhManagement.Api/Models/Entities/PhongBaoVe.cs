namespace NckhManagement.Api.Models.Entities;

public class PhongBaoVe
{
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = string.Empty;
    public int? SucChua { get; set; }
    public bool HoatDong { get; set; } = true;
    public string? GhiChu { get; set; }

    public ICollection<KhungPhongBaoVe> KhungPhongBaoVes { get; set; } = new List<KhungPhongBaoVe>();
    public ICollection<LichBaoVe> LichBaoVes { get; set; } = new List<LichBaoVe>();
}
