namespace NckhManagement.Api.Models.Entities;

public class CauHinhDot
{
    public int MaCauHinh { get; set; }
    public int MaDot { get; set; }
    public int SoTVToiThieu { get; set; }
    public int SoTVToiDa { get; set; }
    public int DieuKienTinChi { get; set; }
    public int SoDeTaiToiDaGVHD { get; set; }
    public decimal NguongTrungLapCanhBao { get; set; }
    public decimal NguongTrungLapChan { get; set; }
    public int SoLanNopLaiBaoCao { get; set; }
    public int SoVongSuaDeCuong { get; set; }
    public int SoTVHoiDongToiThieu { get; set; }
    public decimal NguongChenhLechDiem { get; set; }
    public int SoLanBaoVeLaiToiDa { get; set; }
    public int SoLanGiaHanHoSo { get; set; }
    public int SoDotCamDangKy { get; set; }
    public bool BatBaoCaoGiuaKy { get; set; }
    public bool ChoPhepBoQuaBuocKanban { get; set; }
    public decimal TrongSoGVHD { get; set; }
    public decimal TrongSoGVPB { get; set; }
    public decimal TrongSoHoiDong { get; set; }
    public decimal DiemDat { get; set; }
    public string ThangXepLoai { get; set; } = null!;
    public string DanhMucHoSoBatBuoc { get; set; } = null!;
    public DateTimeOffset NgayTao { get; set; }

    public DotDangKy DotDangKy { get; set; } = null!;
}
