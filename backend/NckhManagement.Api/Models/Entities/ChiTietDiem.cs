namespace NckhManagement.Api.Models.Entities;

public class ChiTietDiem
{
    public int MaDiem { get; set; }
    public int MaTieuChi { get; set; }
    public decimal Diem { get; set; }
    public string? NhanXet { get; set; }

    public DiemDanhGia DiemDanhGia { get; set; } = null!;
    public TieuChiRubric TieuChiRubric { get; set; } = null!;
}
