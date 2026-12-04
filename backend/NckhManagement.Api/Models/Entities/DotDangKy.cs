using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Models.Entities;

public class DotDangKy
{
    public int MaDot { get; set; }
    public string TenDot { get; set; } = string.Empty;
    public DateTimeOffset NgayBatDau { get; set; }
    public DateTimeOffset NgayKetThuc { get; set; }
    public TrangThaiDotDangKy TrangThai { get; set; }
    public bool DaKhoaCauHinh { get; set; }
    public int MaNguoiTao { get; set; }
    public DateTimeOffset NgayTao { get; set; }
    public DateTimeOffset? NgayKichHoat { get; set; }
    public int? ThuTuKichHoat { get; set; }
    public bool DaXoa { get; set; }
    public string? DuLieuWizardNhap { get; set; }

    public NguoiDung NguoiTao { get; set; } = null!;
    public ICollection<MocThoiGian> MocThoiGians { get; set; } = new List<MocThoiGian>();
    public ICollection<LichRanhGiangVien> LichRanhGiangViens { get; set; } = new List<LichRanhGiangVien>();
    public ICollection<KhungPhongBaoVe> KhungPhongBaoVes { get; set; } = new List<KhungPhongBaoVe>();
    public ICollection<TieuChiRubric> TieuChiRubrics { get; set; } = new List<TieuChiRubric>();
    public ICollection<DeTai> DeTais { get; set; } = new List<DeTai>();
    public CauHinhDot? CauHinhDot { get; set; }
    public ICollection<HoiDong> HoiDongs { get; set; } = new List<HoiDong>();
    public ICollection<NhomSinhVien> NhomSinhViens { get; set; } = new List<NhomSinhVien>();
    public ICollection<CamDangKy> CamDangKyDotPhatSinhs { get; set; } = new List<CamDangKy>();
    public ICollection<CamDangKy> CamDangKyDotBatDaus { get; set; } = new List<CamDangKy>();
    public ICollection<YeuCau> YeuCaus { get; set; } = new List<YeuCau>();
    public ICollection<LichSuCauHinhDot> LichSuCauHinhDots { get; set; } = new List<LichSuCauHinhDot>();
}
