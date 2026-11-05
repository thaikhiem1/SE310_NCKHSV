using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class DotDangKyConfiguration : IEntityTypeConfiguration<DotDangKy>
{
    public void Configure(EntityTypeBuilder<DotDangKy> builder)
    {
        builder.ToTable("dotdangky", table =>
            table.HasCheckConstraint(
                "ck_dotdangky_trangthai",
                "trangthai IN ('Nhap', 'DaKichHoat', 'KetThuc')"));

        builder.HasKey(period => period.MaDot);

        builder.Property(period => period.MaDot)
            .HasColumnName("madot")
            .UseIdentityAlwaysColumn();

        builder.Property(period => period.TenDot)
            .HasColumnName("tendot")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(period => period.NgayBatDau)
            .HasColumnName("ngaybatdau")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(period => period.NgayKetThuc)
            .HasColumnName("ngayketthuc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(period => period.TrangThai)
            .HasColumnName("trangthai")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(period => period.DaKhoaCauHinh)
            .HasColumnName("dakhoacauhinh")
            .IsRequired();

        builder.Property(period => period.MaNguoiTao)
            .HasColumnName("manguoitao")
            .IsRequired();

        builder.Property(period => period.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(period => period.NgayKichHoat)
            .HasColumnName("ngaykichhoat")
            .HasColumnType("timestamp with time zone");

        builder.Property(period => period.ThuTuKichHoat)
            .HasColumnName("thutukichhoat");

        // PostgreSQL is the last line of defence against concurrent activations.
        builder.HasIndex(period => period.TrangThai)
            .HasDatabaseName("ux_dotdangky_one_active")
            .IsUnique()
            .HasFilter("trangthai = 'DaKichHoat' AND daxoa = false");

        builder.HasIndex(period => period.ThuTuKichHoat)
            .IsUnique();

        builder.Property(period => period.DaXoa)
            .HasColumnName("daxoa")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(period => period.DuLieuWizardNhap)
            .HasColumnName("dulieuwizardnhap")
            .HasColumnType("jsonb");

        builder.HasOne(period => period.NguoiTao)
            .WithMany()
            .HasForeignKey(period => period.MaNguoiTao)
            .HasConstraintName("fk_dotdangky_nguoidung_manguoitao")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
