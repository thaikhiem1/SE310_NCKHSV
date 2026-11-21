namespace NckhManagement.Api.Models.Entities;

public class TieuChiRubric
{
    public int MaTieuChi { get; set; }
    public int MaDot { get; set; }
    public string TenTieuChi { get; set; } = string.Empty;
    public decimal TrongSo { get; set; }
    public decimal? NguongDiemLiet { get; set; }
    public int ThuTu { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
    public ICollection<ChiTietDiem> ChiTietDiems { get; set; } = new List<ChiTietDiem>();
}
