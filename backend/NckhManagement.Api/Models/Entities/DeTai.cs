using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class DeTai
{
    public int MaDeTai { get; set; }
    public int MaDot { get; set; }
    public string TenDeTai { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? MucTieu { get; set; }
    public NguonDeXuat NguonDeXuat { get; set; }
    public int MaNguoiTao { get; set; }
    public string TrangThai { get; set; } = "GVDang";
    public bool KhoaNhomVaGVHD { get; set; }
    public bool KhoaTenDeTai { get; set; }
    public DateTimeOffset? NgayCNDTXacNhan { get; set; }
    public DateTimeOffset? NgayGVHDXacNhan { get; set; }
    /// <summary>Ngày GVHD xác nhận thực hiện đề tài (chủ nhiệm xác nhận thì ghi <see cref="NgayCNDTXacNhan"/>).</summary>
    public DateTimeOffset? NgayGVHDXacNhanThucHien { get; set; }
    public decimal? DiemTong { get; set; }
    public string? XepLoai { get; set; }
    public DateTimeOffset? NgayCongBo { get; set; }
    public bool DaHuy { get; set; }
    public DateTimeOffset? NgayHuy { get; set; }
    public bool DaLuuTru { get; set; }
    public DateTimeOffset? NgayLuuTru { get; set; }
    public DateTimeOffset NgayTao { get; set; }
    public DateTimeOffset NgayCapNhat { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
    public NguoiDung NguoiTao { get; set; } = null!;
    public ICollection<LichBaoVe> LichBaoVes { get; set; } = new List<LichBaoVe>();
    public ICollection<DiemDanhGia> DiemDanhGias { get; set; } = new List<DiemDanhGia>();
    public ICollection<TongHopDiem> TongHopDiems { get; set; } = new List<TongHopDiem>();
    public ICollection<HoSoLuuTru> HoSoLuuTrus { get; set; } = new List<HoSoLuuTru>();
    public ICollection<SanPhamDauRa> SanPhamDauRas { get; set; } = new List<SanPhamDauRa>();
    public ICollection<ChungNhan> ChungNhans { get; set; } = new List<ChungNhan>();
    public ICollection<PhucKhao> PhucKhaos { get; set; } = new List<PhucKhao>();
    public ICollection<NhatKyHeThong> NhatKyHeThongs { get; set; } = new List<NhatKyHeThong>();
    public ICollection<VaiTroGiangVien> VaiTroGiangViens { get; set; } = new List<VaiTroGiangVien>();
    public ICollection<PhienBanDeTai> PhienBanDeTais { get; set; } = new List<PhienBanDeTai>();
    public ICollection<TaiLieu> TaiLieus { get; set; } = new List<TaiLieu>();
    public ICollection<GiaiDoan> GiaiDoans { get; set; } = new List<GiaiDoan>();
    public ICollection<NghiemThu> NghiemThus { get; set; } = new List<NghiemThu>();
    public ICollection<YeuCau> YeuCaus { get; set; } = new List<YeuCau>();
}
