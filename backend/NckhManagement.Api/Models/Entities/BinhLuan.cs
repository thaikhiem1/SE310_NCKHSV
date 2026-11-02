namespace NckhManagement.Api.Models.Entities;

public class BinhLuan
{
    public int MaBinhLuan { get; set; }
    public int MaDeTai { get; set; }
    public int MaNguoiViet { get; set; }
    public int? MaTaiLieu { get; set; }
    public int? MaCongViec { get; set; }
    public int? MaBinhLuanCha { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public bool DaAn { get; set; }
    public int? MaNguoiAn { get; set; }
    public string? LyDoAn { get; set; }
    public DateTimeOffset NgayTao { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung NguoiViet { get; set; } = null!;
    public TaiLieu? TaiLieu { get; set; }
    public CongViec? CongViec { get; set; }
    public BinhLuan? BinhLuanCha { get; set; }
    public ICollection<BinhLuan> BinhLuanTraLoi { get; set; } = new List<BinhLuan>();
    public NguoiDung? NguoiAn { get; set; }
}
