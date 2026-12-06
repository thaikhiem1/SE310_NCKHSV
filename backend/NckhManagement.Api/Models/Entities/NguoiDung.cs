using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class NguoiDung
{
    public int MaNguoiDung { get; set; }
    public string MaSo { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Khoa { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public VaiTroHeThong VaiTroHeThong { get; set; }
    public bool DaKhoa { get; set; }
    public bool DaXoa { get; set; }
    /// <summary>Cờ bắt buộc đổi mật khẩu khi đăng nhập bằng mật khẩu tạm do Admin cấp/đặt lại.</summary>
    public bool PhaiDoiMatKhau { get; set; }
    public DateTimeOffset NgayTao { get; set; }
    public DateTimeOffset? NgayCapNhat { get; set; }

    public ICollection<DeTai> DeTaisDaTao { get; set; } = new List<DeTai>();
    public ICollection<HoiDong> HoiDongsDaTao { get; set; } = new List<HoiDong>();
    public ICollection<ThanhVienHoiDong> ThanhVienHoiDongs { get; set; } = new List<ThanhVienHoiDong>();
    public ICollection<LichBaoVe> LichBaoVesXacNhanChinhSua { get; set; } = new List<LichBaoVe>();
    public ICollection<LichBaoVe> LichBaoVesChotDiem { get; set; } = new List<LichBaoVe>();
    public ICollection<NhatKyHeThong> NhatKyHeThongs { get; set; } = new List<NhatKyHeThong>();
    public ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
    public ICollection<MauThongBao> MauThongBaosCapNhat { get; set; } = new List<MauThongBao>();
    public ICollection<VaiTroGiangVien> VaiTroGiangViens { get; set; } = new List<VaiTroGiangVien>();
    public ICollection<VaiTroGiangVien> VaiTroGiangVienDaPhanCong { get; set; } = new List<VaiTroGiangVien>();
    public ICollection<PhienBanDeTai> PhienBanDeTaisDaSua { get; set; } = new List<PhienBanDeTai>();
    public ICollection<NhomSinhVien> NhomSinhViensTruongNhom { get; set; } = new List<NhomSinhVien>();
    public ICollection<ThanhVienNhom> ThanhVienNhoms { get; set; } = new List<ThanhVienNhom>();
    public ICollection<ThanhVienNhom> ThanhVienNhomsDaMoi { get; set; } = new List<ThanhVienNhom>();
    public ICollection<ThanhVienNhom> ThanhVienNhomsDaDuyetRoi { get; set; } = new List<ThanhVienNhom>();
    public ICollection<TaiLieu> TaiLieusDaNop { get; set; } = new List<TaiLieu>();
    public ICollection<PhanBienTaiLieu> PhanBienTaiLieus { get; set; } = new List<PhanBienTaiLieu>();
    public ICollection<GiaiDoan> GiaiDoansDaTao { get; set; } = new List<GiaiDoan>();
    public ICollection<CongViec> CongViecsDuocGiao { get; set; } = new List<CongViec>();
    public ICollection<CongViec> CongViecsDaTao { get; set; } = new List<CongViec>();
    public ICollection<BinhLuan> BinhLuansDaViet { get; set; } = new List<BinhLuan>();
    public ICollection<BinhLuan> BinhLuansDaAn { get; set; } = new List<BinhLuan>();
    public ICollection<NghiemThu> NghiemThusDaDanhGia { get; set; } = new List<NghiemThu>();
    public ICollection<CamDangKy> CamDangKySinhViens { get; set; } = new List<CamDangKy>();
    public ICollection<CamDangKy> CamDangKyMienTrus { get; set; } = new List<CamDangKy>();
    public ICollection<YeuCau> YeuCausDaGui { get; set; } = new List<YeuCau>();
    public ICollection<YeuCau> YeuCausDaDuyet { get; set; } = new List<YeuCau>();
    public ICollection<LichSuCauHinhDot> LichSuCauHinhDots { get; set; } = new List<LichSuCauHinhDot>();
    public ICollection<LichRanhGiangVien> LichRanhGiangViens { get; set; } = new List<LichRanhGiangVien>();
    public ICollection<DiemDanhGia> DiemDanhGiasDaCham { get; set; } = new List<DiemDanhGia>();
    public ICollection<TongHopDiem> TongHopDiemsDaCongBo { get; set; } = new List<TongHopDiem>();
    public ICollection<HoSoLuuTru> HoSoLuuTrusDaXacNhanGVHD { get; set; } = new List<HoSoLuuTru>();
    public ICollection<HoSoLuuTru> HoSoLuuTrusDaKiemTraKhoa { get; set; } = new List<HoSoLuuTru>();
    public ICollection<ChungNhan> ChungNhansDaCap { get; set; } = new List<ChungNhan>();
    public ICollection<PhucKhao> PhucKhaosDaGui { get; set; } = new List<PhucKhao>();
    public ICollection<PhucKhao> PhucKhaosDuocChuyenDen { get; set; } = new List<PhucKhao>();
    public ICollection<PhucKhao> PhucKhaosDaXuLy { get; set; } = new List<PhucKhao>();
}
