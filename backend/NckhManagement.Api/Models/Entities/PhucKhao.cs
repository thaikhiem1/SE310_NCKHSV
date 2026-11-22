namespace NckhManagement.Api.Models.Entities;

public class PhucKhao
{
    public int MaPhucKhao { get; set; }
    public int MaDeTai { get; set; }
    public int? MaDiem { get; set; }
    public int? MaTongHop { get; set; }
    public int MaNguoiGui { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public string? MinhChung { get; set; }
    public string TrangThai { get; set; } = "ChoXuLy";
    public int? MaNguoiDuocChuyen { get; set; }
    public string? PhanHoi { get; set; }
    public string? KetQua { get; set; }
    public int? MaNguoiXuLy { get; set; }
    public DateTimeOffset NgayGui { get; set; }
    public DateTimeOffset? NgayXuLy { get; set; }
    public decimal DiemCu { get; set; }
    public decimal? DiemMoi { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public DiemDanhGia? DiemDanhGia { get; set; }
    public TongHopDiem? TongHopDiem { get; set; }
    public NguoiDung NguoiGui { get; set; } = null!;
    public NguoiDung? NguoiDuocChuyen { get; set; }
    public NguoiDung? NguoiXuLy { get; set; }
}
