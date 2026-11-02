namespace NckhManagement.Api.Models.Entities;

public class NhomSinhVien
{
    public int MaNhom { get; set; }
    public int MaDot { get; set; }
    public int? MaDeTai { get; set; }
    public int MaTruongNhom { get; set; }
    public bool DaXoa { get; set; }
    public DateTimeOffset NgayTao { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
    public DeTai? DeTai { get; set; }
    public NguoiDung TruongNhom { get; set; } = null!;
    public ICollection<ThanhVienNhom> ThanhVienNhoms { get; set; } = new List<ThanhVienNhom>();
}
