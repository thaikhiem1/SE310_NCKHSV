using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class NguoiDungConfiguration : IEntityTypeConfiguration<NguoiDung>
{
    public void Configure(EntityTypeBuilder<NguoiDung> builder)
    {
        builder.ToTable("nguoidung", table =>
            table.HasCheckConstraint(
                "ck_nguoidung_vairohethong",
                "vairohethong IN ('SinhVien', 'GiangVien', 'Khoa', 'Admin')"));

        builder.HasKey(user => user.MaNguoiDung);

        builder.Property(user => user.MaNguoiDung)
            .HasColumnName("manguoidung")
            .UseIdentityByDefaultColumn();

        builder.Property(user => user.MaSo)
            .HasColumnName("maso")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(user => user.HoTen)
            .HasColumnName("hoten")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(user => user.Email)
            .HasColumnName("email")
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(user => user.Khoa)
            .HasColumnName("khoa")
            .HasMaxLength(150);

        builder.Property(user => user.PasswordHash)
            .HasColumnName("password_hash")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(user => user.VaiTroHeThong)
            .HasColumnName("vairohethong")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(user => user.DaKhoa)
            .HasColumnName("dakhoa")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(user => user.DaXoa)
            .HasColumnName("daxoa")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(user => user.PhaiDoiMatKhau)
            .HasColumnName("phaidoimatkhau")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(user => user.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(user => user.NgayCapNhat)
            .HasColumnName("ngaycapnhat")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(user => user.MaSo)
            .IsUnique();

        builder.HasIndex(user => user.Email)
            .IsUnique();
    }
}
