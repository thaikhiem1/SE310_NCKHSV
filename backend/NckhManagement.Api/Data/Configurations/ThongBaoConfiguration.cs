using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;
    
namespace NckhManagement.Api.Data.Configurations;

public class ThongBaoConfiguration : IEntityTypeConfiguration<ThongBao>
{
    public void Configure(EntityTypeBuilder<ThongBao> builder)
    {
        builder.ToTable("thongbao", table =>
        {
            table.HasCheckConstraint(
                "ck_thongbao_kenhgui",
                "kenhgui IN ('TrongHeThong', 'Email', 'ZaloZNS')");
            table.HasCheckConstraint(
                "ck_thongbao_trangthaigui",
                "trangthaigui IN ('ChoGui', 'DaGui', 'Loi')");
        });

        builder.HasKey(notification => notification.MaThongBao);

        builder.Property(notification => notification.MaThongBao)
            .HasColumnName("mathongbao")
            .UseIdentityByDefaultColumn();

        builder.Property(notification => notification.MaNguoiDung)
            .HasColumnName("manguoidung")
            .IsRequired();

        builder.Property(notification => notification.LoaiThongBao)
            .HasColumnName("loaithongbao")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(notification => notification.KenhGui)
            .HasColumnName("kenhgui")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(notification => notification.TieuDe)
            .HasColumnName("tieude")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(notification => notification.NoiDung)
            .HasColumnName("noidung")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(notification => notification.LoaiDoiTuong)
            .HasColumnName("loaidoituong")
            .HasMaxLength(40);

        builder.Property(notification => notification.MaDoiTuong)
            .HasColumnName("madoituong");

        builder.Property(notification => notification.MaMoc)
            .HasColumnName("mamoc");

        builder.Property(notification => notification.SoNgayTruocHan)
            .HasColumnName("songaytruochan");

        builder.Property(notification => notification.NgayNhac)
            .HasColumnName("ngaynhac")
            .HasColumnType("timestamp with time zone");

        builder.Property(notification => notification.TrangThaiGui)
            .HasColumnName("trangthaigui")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(TrangThaiGuiThongBao.ChoGui)
            .IsRequired();

        builder.Property(notification => notification.DaDoc)
            .HasColumnName("dadoc")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(notification => notification.NgayGui)
            .HasColumnName("ngaygui")
            .HasColumnType("timestamp with time zone");

        builder.Property(notification => notification.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne(notification => notification.NguoiDung)
            .WithMany(user => user.ThongBaos)
            .HasForeignKey(notification => notification.MaNguoiDung)
            .HasConstraintName("thongbao_manguoidung_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.MaMau).HasColumnName("mamau");
        builder.Property(x => x.MaSuKien).HasColumnName("masukien").HasMaxLength(120);
        builder.Property(x => x.LoiGui).HasColumnName("loigui").HasMaxLength(1000);
        builder.Property(x => x.SoLanThu).HasColumnName("solanthu")
            .HasDefaultValue((short)0).IsRequired();
        builder.HasOne(x => x.MauThongBao).WithMany().HasForeignKey(x => x.MaMau)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.MaSuKien, x.MaNguoiDung, x.KenhGui })
            .IsUnique().HasFilter("masukien IS NOT NULL")
            .HasDatabaseName("uq_thongbao_sukien_nguoinhan_kenh");
        builder.HasIndex(x => new { x.MaNguoiDung, x.DaDoc, x.NgayTao })
            .HasDatabaseName("ix_thongbao_hopthu");

        builder.HasOne(notification => notification.MocThoiGian)
            .WithMany(milestone => milestone.ThongBaos)
            .HasForeignKey(notification => notification.MaMoc)
            .HasConstraintName("thongbao_mamoc_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
