namespace NckhManagement.Api.Models.Entities;

public class DiemDanhGia
{
    public int MaDiem { get; set; }
    public int MaDeTai { get; set; }
    public int MaNguoiCham { get; set; }
    public int? MaLich { get; set; }
    public string LoaiDiem { get; set; } = string.Empty;
    public decimal DiemSo { get; set; }
    public bool DiemLiet { get; set; }
    public string? LyDoDiemLiet { get; set; }
    public string? NhanXet { get; set; }
    public DateTimeOffset ThoiGianNhap { get; set; }
    public DateTimeOffset? ThoiGianChot { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung NguoiCham { get; set; } = null!;
    public LichBaoVe? LichBaoVe { get; set; }
    public ICollection<ChiTietDiem> ChiTietDiems { get; set; } = new List<ChiTietDiem>();
    public ICollection<PhucKhao> PhucKhaos { get; set; } = new List<PhucKhao>();
}
