namespace NckhManagement.Api.Models.Entities;

/// <summary>Cấu hình định mức kinh phí tối đa và tỷ lệ tạm ứng theo từng đợt (UC-50).</summary>
public class CauHinhKinhPhiDot
{
    public int MaCauHinhKinhPhi { get; set; }
    public int MaDot { get; set; }
    public decimal HanMucToiDaMoiDeTai { get; set; }
    public decimal TyLeTamUngToiDa { get; set; } = 50m;
    public bool BatBuocQuyetToanTruocNghiemThu { get; set; } = true;
    public bool ChoPhepBoSungDuToan { get; set; } = true;
    public string? GhiChu { get; set; }
    public int? MaNguoiCapNhat { get; set; }
    public DateTimeOffset NgayCapNhat { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
}

/// <summary>Dự toán kinh phí theo phiên bản của một đề tài (UC-51, UC-52, UC-53).</summary>
public class DuToanKinhPhi
{
    public int MaDuToan { get; set; }
    public int MaDeTai { get; set; }
    public int PhienBan { get; set; } = 1;
    public decimal TongDuToan { get; set; }
    public decimal? HanMucDuocCap { get; set; }
    public string TrangThai { get; set; } = "Nhap";
    public string? LyDo { get; set; }
    public int MaNguoiTao { get; set; }
    public int? MaNguoiXacNhanGVHD { get; set; }
    public DateTimeOffset? NgayXacNhanGVHD { get; set; }
    public int? MaNguoiDuyetKhoa { get; set; }
    public DateTimeOffset? NgayDuyetKhoa { get; set; }
    public DateTimeOffset NgayTao { get; set; }
    public DateTimeOffset NgayCapNhat { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public NguoiDung NguoiTao { get; set; } = null!;
    public ICollection<HangMucDuToan> HangMucs { get; set; } = new List<HangMucDuToan>();
    public ICollection<KhoanChiKinhPhi> KhoanChis { get; set; } = new List<KhoanChiKinhPhi>();
}

/// <summary>Chi tiết từng hạng mục chi phí trong một phiên bản dự toán.</summary>
public class HangMucDuToan
{
    public int MaHangMuc { get; set; }
    public int MaDuToan { get; set; }
    public string LoaiChiPhi { get; set; } = null!;
    public string TenKhoanMuc { get; set; } = null!;
    public decimal SoTienDuKien { get; set; }
    public string? GhiChu { get; set; }

    public DuToanKinhPhi DuToan { get; set; } = null!;
}

/// <summary>Khoản tạm ứng, thanh toán hoặc hoàn ứng thực tế gắn với chứng từ (UC-54, UC-55).</summary>
public class KhoanChiKinhPhi
{
    public int MaKhoanChi { get; set; }
    public int MaDeTai { get; set; }
    public int MaDuToan { get; set; }
    public int? MaHangMuc { get; set; }
    public string LoaiGiaoDich { get; set; } = null!;
    public decimal SoTienDeNghi { get; set; }
    public decimal? SoTienDuyet { get; set; }
    public string NoiDung { get; set; } = null!;
    public int? MaTaiLieuChungTu { get; set; }
    public string TrangThai { get; set; } = "ChoGVHD";
    public string? MaThamChieuGiaiNgan { get; set; }
    public string? LyDoTuChoi { get; set; }
    public int MaNguoiDeNghi { get; set; }
    public int? MaNguoiXacNhanGVHD { get; set; }
    public DateTimeOffset? NgayXacNhanGVHD { get; set; }
    public int? MaNguoiDuyetKhoa { get; set; }
    public DateTimeOffset? NgayDuyetKhoa { get; set; }
    public int? MaNguoiGiaiNgan { get; set; }
    public DateTimeOffset? NgayGiaiNgan { get; set; }
    public DateTimeOffset NgayTao { get; set; }
    public DateTimeOffset NgayCapNhat { get; set; }

    public DeTai DeTai { get; set; } = null!;
    public DuToanKinhPhi DuToan { get; set; } = null!;
    public HangMucDuToan? HangMuc { get; set; }
    public TaiLieu? TaiLieuChungTu { get; set; }
    public NguoiDung NguoiDeNghi { get; set; } = null!;
}
