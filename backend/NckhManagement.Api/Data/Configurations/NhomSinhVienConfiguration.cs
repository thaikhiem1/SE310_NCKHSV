using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class NhomSinhVienConfiguration : IEntityTypeConfiguration<NhomSinhVien>
{
    public void Configure(EntityTypeBuilder<NhomSinhVien> builder)
    {
        builder.ToTable("nhomsinhvien");

        builder.HasKey(group => group.MaNhom);

        builder.Property(group => group.MaNhom)
            .HasColumnName("manhom")
            .UseIdentityByDefaultColumn();

        builder.Property(group => group.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.Property(group => group.MaDeTai)
            .HasColumnName("madetai");

        builder.Property(group => group.MaTruongNhom)
            .HasColumnName("matruongnhom")
            .IsRequired();

        builder.Property(group => group.DaXoa)
            .HasColumnName("daxoa")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(group => group.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasAlternateKey(group => new { group.MaNhom, group.MaDot })
            .HasName("uq_nhom_dot");

        builder.HasIndex(group => group.MaDeTai)
            .IsUnique();

        builder.HasOne(group => group.DotDangKy)
            .WithMany(period => period.NhomSinhViens)
            .HasForeignKey(group => group.MaDot)
            .HasConstraintName("nhomsinhvien_madot_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(group => group.DeTai)
            .WithOne()
            .HasForeignKey<NhomSinhVien>(group => group.MaDeTai)
            .HasConstraintName("nhomsinhvien_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(group => group.TruongNhom)
            .WithMany(user => user.NhomSinhViensTruongNhom)
            .HasForeignKey(group => group.MaTruongNhom)
            .HasConstraintName("nhomsinhvien_matruongnhom_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
