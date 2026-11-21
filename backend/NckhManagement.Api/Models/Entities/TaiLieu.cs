using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class TaiLieu
{
    public int MaTaiLieu { get; set; }
    public int MaDeTai { get; set; }
    public int MaNguoiNop { get; set; }
    public string LoaiTaiLieu { get; set; } = string.Empty;
    public KieuNguonTaiLieu KieuNguon { get; set; }
    public string DuongDan { get; set; } = string.Empty;
    public int PhienBan { get; set; } = 1;
    public string TrangThai { get; set; } = string.Empty;
    public bool QuaHan { get; set; }
    public string? Snapshot { get; set; }
    public string? GhiChu { get; set; }
    public DateTimeOffset NgayNop { get; set; }
    public int? MaTaiLieuThayThe { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung NguoiNop { get; set; } = null!;
    public TaiLieu? TaiLieuThayThe { get; set; }
    public ICollection<TaiLieu> TaiLieusThayThe { get; set; } = new List<TaiLieu>();
    public ICollection<PhanBienTaiLieu> PhanBienTaiLieus { get; set; } = new List<PhanBienTaiLieu>();
    public ICollection<ChiTietHoSoLuuTru> ChiTietHoSoLuuTrus { get; set; } = new List<ChiTietHoSoLuuTru>();
    public ICollection<SanPhamDauRa> SanPhamDauRas { get; set; } = new List<SanPhamDauRa>();
    public ICollection<ChungNhan> ChungNhans { get; set; } = new List<ChungNhan>();
}
