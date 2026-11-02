using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class CamDangKy
{
    public int MaCam { get; set; }
    public int MaSinhVien { get; set; }
    public int MaDeTai { get; set; }
    public int MaDotPhatSinh { get; set; }
    public int? MaDotBatDau { get; set; }
    public int SoDotBiCam { get; set; }
    public TrangThaiCamDangKy TrangThai { get; set; }
    public int? MaNguoiMienTru { get; set; }
    public string? LyDoMienTru { get; set; }
    public DateTimeOffset? NgayMienTru { get; set; }
    public DateTimeOffset NgayTao { get; set; }
    public int MaNghiemThu { get; set; }

    public NguoiDung SinhVien { get; set; } = null!;
    public DeTai DeTai { get; set; } = null!;
    public DotDangKy DotPhatSinh { get; set; } = null!;
    public DotDangKy? DotBatDau { get; set; }
    public NguoiDung? NguoiMienTru { get; set; }
    public NghiemThu NghiemThu { get; set; } = null!;
}
