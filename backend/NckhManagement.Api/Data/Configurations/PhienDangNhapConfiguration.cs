using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class PhienDangNhapConfiguration : IEntityTypeConfiguration<PhienDangNhap>
{
    public void Configure(EntityTypeBuilder<PhienDangNhap> builder)
    {
        builder.ToTable("phiendangnhap");

        builder.HasKey(session => session.MaPhien);

        builder.Property(session => session.MaPhien)
            .HasColumnName("maphien");

        builder.Property(session => session.MaNguoiDung)
            .HasColumnName("manguoidung")
            .IsRequired();

        builder.Property(session => session.ThoiGianTao)
            .HasColumnName("thoigiantao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(session => session.ThoiGianHetHan)
            .HasColumnName("thoigianhethan")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(session => session.ThoiGianThuHoi)
            .HasColumnName("thoigianthuhoi")
            .HasColumnType("timestamp with time zone");

        builder.Property(session => session.DiaChiIP)
            .HasColumnName("diachiip")
            .HasMaxLength(45);

        builder.Property(session => session.UserAgent)
            .HasColumnName("useragent")
            .HasMaxLength(512);

        builder.HasOne(session => session.NguoiDung)
            .WithMany()
            .HasForeignKey(session => session.MaNguoiDung)
            .HasConstraintName("phiendangnhap_manguoidung_fkey")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(session => session.MaNguoiDung)
            .HasDatabaseName("IX_phiendangnhap_manguoidung");
    }
}
