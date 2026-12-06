using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class CauHinhKinhPhiDotConfiguration : IEntityTypeConfiguration<CauHinhKinhPhiDot>
{
    public void Configure(EntityTypeBuilder<CauHinhKinhPhiDot> builder)
    {
        builder.ToTable("cauhinhkinhphidot", table =>
        {
            table.HasCheckConstraint("ck_chkpd_hanmuc", "hanmuctoidamoidetai >= 0");
            table.HasCheckConstraint("ck_chkpd_tamung", "tyletamungtoida >= 0 AND tyletamungtoida <= 100");
        });

        builder.HasKey(x => x.MaCauHinhKinhPhi);
        builder.Property(x => x.MaCauHinhKinhPhi).HasColumnName("macauhinhkinhphi").UseIdentityByDefaultColumn();
        builder.Property(x => x.MaDot).HasColumnName("madot").IsRequired();
        builder.Property(x => x.HanMucToiDaMoiDeTai).HasColumnName("hanmuctoidamoidetai").HasColumnType("numeric(18,0)").IsRequired();
        builder.Property(x => x.TyLeTamUngToiDa).HasColumnName("tyletamungtoida").HasColumnType("numeric(5,2)").HasDefaultValue(50m).IsRequired();
        builder.Property(x => x.BatBuocQuyetToanTruocNghiemThu).HasColumnName("batbuocquyettoantruocnghiemthu").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.ChoPhepBoSungDuToan).HasColumnName("chophepbo_sungdutoan").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.GhiChu).HasColumnName("ghichu").HasMaxLength(1000);
        builder.Property(x => x.MaNguoiCapNhat).HasColumnName("manguoicapnhat");
        builder.Property(x => x.NgayCapNhat).HasColumnName("ngaycapnhat").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();

        builder.HasIndex(x => x.MaDot).IsUnique();
        builder.HasOne(x => x.DotDangKy).WithMany().HasForeignKey(x => x.MaDot).OnDelete(DeleteBehavior.Cascade);
    }
}

public class DuToanKinhPhiConfiguration : IEntityTypeConfiguration<DuToanKinhPhi>
{
    public void Configure(EntityTypeBuilder<DuToanKinhPhi> builder)
    {
        builder.ToTable("dutoankinhphi", table =>
        {
            table.HasCheckConstraint("ck_dutoan_phienban", "phienban >= 1");
            table.HasCheckConstraint("ck_dutoan_tong", "tongdutoan > 0");
            table.HasCheckConstraint("ck_dutoan_hanmuc", "hanmucduoccap IS NULL OR hanmucduoccap >= 0");
            table.HasCheckConstraint("ck_dutoan_trangthai", "trangthai IN ('Nhap','ChoGVHD','ChoKhoa','DaDuyet','TuChoi','ThayThe')");
        });

        builder.HasKey(x => x.MaDuToan);
        builder.Property(x => x.MaDuToan).HasColumnName("madutoan").UseIdentityByDefaultColumn();
        builder.Property(x => x.MaDeTai).HasColumnName("madetai").IsRequired();
        builder.Property(x => x.PhienBan).HasColumnName("phienban").HasDefaultValue(1).IsRequired();
        builder.Property(x => x.TongDuToan).HasColumnName("tongdutoan").HasColumnType("numeric(18,0)").IsRequired();
        builder.Property(x => x.HanMucDuocCap).HasColumnName("hanmucduoccap").HasColumnType("numeric(18,0)");
        builder.Property(x => x.TrangThai).HasColumnName("trangthai").HasMaxLength(20).HasDefaultValue("Nhap").IsRequired();
        builder.Property(x => x.LyDo).HasColumnName("lydo").HasColumnType("text");
        builder.Property(x => x.MaNguoiTao).HasColumnName("manguoitao").IsRequired();
        builder.Property(x => x.MaNguoiXacNhanGVHD).HasColumnName("manguoixacnhangvhd");
        builder.Property(x => x.NgayXacNhanGVHD).HasColumnName("ngayxacnhangvhd").HasColumnType("timestamp with time zone");
        builder.Property(x => x.MaNguoiDuyetKhoa).HasColumnName("manguoiduyetkhoa");
        builder.Property(x => x.NgayDuyetKhoa).HasColumnName("ngayduyetkhoa").HasColumnType("timestamp with time zone");
        builder.Property(x => x.NgayTao).HasColumnName("ngaytao").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();
        builder.Property(x => x.NgayCapNhat).HasColumnName("ngaycapnhat").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();

        builder.HasIndex(x => new { x.MaDeTai, x.PhienBan }).IsUnique();
        builder.HasOne(x => x.DeTai).WithMany().HasForeignKey(x => x.MaDeTai).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.NguoiTao).WithMany().HasForeignKey(x => x.MaNguoiTao).OnDelete(DeleteBehavior.Restrict);
    }
}

public class HangMucDuToanConfiguration : IEntityTypeConfiguration<HangMucDuToan>
{
    public void Configure(EntityTypeBuilder<HangMucDuToan> builder)
    {
        builder.ToTable("hangmucdutoan", table =>
        {
            table.HasCheckConstraint("ck_hangmuc_sotien", "sotiendukien > 0");
            table.HasCheckConstraint("ck_hangmuc_loai", "loaichiphi IN ('VatTuThietBi','DuLieuCloud','InAnKhaoSat','CongBoKhoaHoc','Khac')");
        });

        builder.HasKey(x => x.MaHangMuc);
        builder.Property(x => x.MaHangMuc).HasColumnName("mahangmuc").UseIdentityByDefaultColumn();
        builder.Property(x => x.MaDuToan).HasColumnName("madutoan").IsRequired();
        builder.Property(x => x.LoaiChiPhi).HasColumnName("loaichiphi").HasMaxLength(30).IsRequired();
        builder.Property(x => x.TenKhoanMuc).HasColumnName("tenkhoanmuc").HasMaxLength(200).IsRequired();
        builder.Property(x => x.SoTienDuKien).HasColumnName("sotiendukien").HasColumnType("numeric(18,0)").IsRequired();
        builder.Property(x => x.GhiChu).HasColumnName("ghichu").HasMaxLength(500);

        builder.HasOne(x => x.DuToan).WithMany(d => d.HangMucs).HasForeignKey(x => x.MaDuToan).OnDelete(DeleteBehavior.Cascade);
    }
}

public class KhoanChiKinhPhiConfiguration : IEntityTypeConfiguration<KhoanChiKinhPhi>
{
    public void Configure(EntityTypeBuilder<KhoanChiKinhPhi> builder)
    {
        builder.ToTable("khoanchikinhphi", table =>
        {
            table.HasCheckConstraint("ck_khoanchi_loai", "loaigiaodich IN ('TamUng','ThanhToan','HoanUng')");
            table.HasCheckConstraint("ck_khoanchi_sotien", "sotiendenghi > 0 AND (sotienduyet IS NULL OR sotienduyet >= 0)");
            table.HasCheckConstraint("ck_khoanchi_trangthai", "trangthai IN ('ChoGVHD','ChoKhoa','DaDuyet','DaGiaiNgan','TuChoi')");
        });

        builder.HasKey(x => x.MaKhoanChi);
        builder.Property(x => x.MaKhoanChi).HasColumnName("makhoanchi").UseIdentityByDefaultColumn();
        builder.Property(x => x.MaDeTai).HasColumnName("madetai").IsRequired();
        builder.Property(x => x.MaDuToan).HasColumnName("madutoan").IsRequired();
        builder.Property(x => x.MaHangMuc).HasColumnName("mahangmuc");
        builder.Property(x => x.LoaiGiaoDich).HasColumnName("loaigiaodich").HasMaxLength(20).IsRequired();
        builder.Property(x => x.SoTienDeNghi).HasColumnName("sotiendenghi").HasColumnType("numeric(18,0)").IsRequired();
        builder.Property(x => x.SoTienDuyet).HasColumnName("sotienduyet").HasColumnType("numeric(18,0)");
        builder.Property(x => x.NoiDung).HasColumnName("noidung").HasColumnType("text").IsRequired();
        builder.Property(x => x.MaTaiLieuChungTu).HasColumnName("matailieuchungtu");
        builder.Property(x => x.TrangThai).HasColumnName("trangthai").HasMaxLength(20).HasDefaultValue("ChoGVHD").IsRequired();
        builder.Property(x => x.MaThamChieuGiaiNgan).HasColumnName("mathamchieugiaingan").HasMaxLength(100);
        builder.Property(x => x.LyDoTuChoi).HasColumnName("lydotuchoi").HasColumnType("text");
        builder.Property(x => x.MaNguoiDeNghi).HasColumnName("manguoidenghi").IsRequired();
        builder.Property(x => x.MaNguoiXacNhanGVHD).HasColumnName("manguoixacnhangvhd");
        builder.Property(x => x.NgayXacNhanGVHD).HasColumnName("ngayxacnhangvhd").HasColumnType("timestamp with time zone");
        builder.Property(x => x.MaNguoiDuyetKhoa).HasColumnName("manguoiduyetkhoa");
        builder.Property(x => x.NgayDuyetKhoa).HasColumnName("ngayduyetkhoa").HasColumnType("timestamp with time zone");
        builder.Property(x => x.MaNguoiGiaiNgan).HasColumnName("manguoigiaingan");
        builder.Property(x => x.NgayGiaiNgan).HasColumnName("ngaygiaingan").HasColumnType("timestamp with time zone");
        builder.Property(x => x.NgayTao).HasColumnName("ngaytao").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();
        builder.Property(x => x.NgayCapNhat).HasColumnName("ngaycapnhat").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();

        builder.HasOne(x => x.DeTai).WithMany().HasForeignKey(x => x.MaDeTai).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.DuToan).WithMany(d => d.KhoanChis).HasForeignKey(x => x.MaDuToan).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.HangMuc).WithMany().HasForeignKey(x => x.MaHangMuc).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.TaiLieuChungTu).WithMany().HasForeignKey(x => x.MaTaiLieuChungTu).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.NguoiDeNghi).WithMany().HasForeignKey(x => x.MaNguoiDeNghi).OnDelete(DeleteBehavior.Restrict);
    }
}
