using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class YeuCau
{
    public int MaYeuCau { get; set; }
    public string LoaiYeuCau { get; set; } = string.Empty;
    public int? MaDot { get; set; }
    public int? MaDeTai { get; set; }
    public int? MaLichBaoVe { get; set; }
    public int MaNguoiGui { get; set; }
    public string LyDo { get; set; } = string.Empty;
    public string? NoiDungDeXuat { get; set; }
    public TrangThaiYeuCau TrangThai { get; set; } = TrangThaiYeuCau.ChoDuyet;
    public int? MaNguoiDuyet { get; set; }
    public DateTimeOffset NgayGui { get; set; }
    public DateTimeOffset? NgayDuyet { get; set; }
    public DateTimeOffset? HanMoi { get; set; }
    public string? GhiChuDuyet { get; set; }

    public DotDangKy? DotDangKy { get; set; }
    public DeTai? DeTai { get; set; }
    public LichBaoVe? LichBaoVe { get; set; }
    public NguoiDung NguoiGui { get; set; } = null!;
    public NguoiDung? NguoiDuyet { get; set; }
    public ICollection<LichSuCauHinhDot> LichSuCauHinhDots { get; set; } = new List<LichSuCauHinhDot>();
}
