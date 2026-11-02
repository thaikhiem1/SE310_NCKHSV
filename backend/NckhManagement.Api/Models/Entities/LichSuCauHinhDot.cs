namespace NckhManagement.Api.Models.Entities;

public class LichSuCauHinhDot
{
    public long MaLichSu { get; set; }
    public int MaDot { get; set; }
    public int? MaYeuCau { get; set; }
    public int MaNguoiThayDoi { get; set; }
    public int PhienBan { get; set; }
    public string GiaTriCu { get; set; } = string.Empty;
    public string GiaTriMoi { get; set; } = string.Empty;
    public string LyDo { get; set; } = string.Empty;
    public DateTimeOffset NgayThayDoi { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
    public YeuCau? YeuCau { get; set; }
    public NguoiDung NguoiThayDoi { get; set; } = null!;
}
