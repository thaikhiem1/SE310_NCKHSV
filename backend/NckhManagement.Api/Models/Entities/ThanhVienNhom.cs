using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class ThanhVienNhom
{
    public int MaThanhVien { get; set; }
    public int MaNhom { get; set; }
    public int MaDot { get; set; }
    public int MaSinhVien { get; set; }
    public TrangThaiThanhVienNhom TrangThai { get; set; }
    public DateTimeOffset NgayMoi { get; set; }
    public DateTimeOffset? NgayThamGia { get; set; }
    public DateTimeOffset? NgayRoi { get; set; }
    public int? MaNguoiMoi { get; set; }
    public int? MaNguoiDuyetRoi { get; set; }

    public NhomSinhVien NhomSinhVien { get; set; } = null!;
    public NguoiDung SinhVien { get; set; } = null!;
    public NguoiDung? NguoiMoi { get; set; }
    public NguoiDung? NguoiDuyetRoi { get; set; }
}
