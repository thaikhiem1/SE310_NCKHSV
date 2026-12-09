using Microsoft.EntityFrameworkCore;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data;

public class AppDbContext : DbContext
{
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<DotDangKy> DotDangKys => Set<DotDangKy>();
    public DbSet<MocThoiGian> MocThoiGians => Set<MocThoiGian>();
    public DbSet<TieuChiRubric> TieuChiRubrics => Set<TieuChiRubric>();
    public DbSet<DeTai> DeTais => Set<DeTai>();
    public DbSet<CauHinhDot> CauHinhDots => Set<CauHinhDot>();
    public DbSet<HoiDong> HoiDongs => Set<HoiDong>();
    public DbSet<ThanhVienHoiDong> ThanhVienHoiDongs => Set<ThanhVienHoiDong>();
    public DbSet<LichBaoVe> LichBaoVes => Set<LichBaoVe>();
    public DbSet<LichRanhGiangVien> LichRanhGiangViens => Set<LichRanhGiangVien>();
    public DbSet<PhongBaoVe> PhongBaoVes => Set<PhongBaoVe>();
    public DbSet<KhungPhongBaoVe> KhungPhongBaoVes => Set<KhungPhongBaoVe>();
    public DbSet<DiemDanhGia> DiemDanhGias => Set<DiemDanhGia>();
    public DbSet<ChiTietDiem> ChiTietDiems => Set<ChiTietDiem>();
    public DbSet<TongHopDiem> TongHopDiems => Set<TongHopDiem>();
    public DbSet<ChiMucLuuTru> ChiMucLuuTrus => Set<ChiMucLuuTru>();
    public DbSet<HoSoLuuTru> HoSoLuuTrus => Set<HoSoLuuTru>();
    public DbSet<ChiTietHoSoLuuTru> ChiTietHoSoLuuTrus => Set<ChiTietHoSoLuuTru>();
    public DbSet<SanPhamDauRa> SanPhamDauRas => Set<SanPhamDauRa>();
    public DbSet<ChungNhan> ChungNhans => Set<ChungNhan>();
    public DbSet<PhucKhao> PhucKhaos => Set<PhucKhao>();
    public DbSet<NhatKyHeThong> NhatKyHeThongs => Set<NhatKyHeThong>();
    public DbSet<ThongBao> ThongBaos => Set<ThongBao>();
    public DbSet<MauThongBao> MauThongBaos => Set<MauThongBao>();
    public DbSet<VaiTroGiangVien> VaiTroGiangViens => Set<VaiTroGiangVien>();
    public DbSet<PhienBanDeTai> PhienBanDeTais => Set<PhienBanDeTai>();
    public DbSet<NhomSinhVien> NhomSinhViens => Set<NhomSinhVien>();
    public DbSet<ThanhVienNhom> ThanhVienNhoms => Set<ThanhVienNhom>();
    public DbSet<TaiLieu> TaiLieus => Set<TaiLieu>();
    public DbSet<PhanBienTaiLieu> PhanBienTaiLieus => Set<PhanBienTaiLieu>();
    public DbSet<GiaiDoan> GiaiDoans => Set<GiaiDoan>();
    public DbSet<CongViec> CongViecs => Set<CongViec>();
    public DbSet<BinhLuan> BinhLuans => Set<BinhLuan>();
    public DbSet<NghiemThu> NghiemThus => Set<NghiemThu>();
    public DbSet<CamDangKy> CamDangKys => Set<CamDangKy>();
    public DbSet<YeuCau> YeuCaus => Set<YeuCau>();
    public DbSet<LichSuCauHinhDot> LichSuCauHinhDots => Set<LichSuCauHinhDot>();
    public DbSet<PhienDangNhap> PhienDangNhaps => Set<PhienDangNhap>();
    public DbSet<CauHinhKinhPhiDot> CauHinhKinhPhiDots => Set<CauHinhKinhPhiDot>();
    public DbSet<DuToanKinhPhi> DuToanKinhPhis => Set<DuToanKinhPhi>();
    public DbSet<HangMucDuToan> HangMucDuToans => Set<HangMucDuToan>();
    public DbSet<KhoanChiKinhPhi> KhoanChiKinhPhis => Set<KhoanChiKinhPhi>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
