using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class LichRanhGiangVienConfiguration : IEntityTypeConfiguration<LichRanhGiangVien>
{
    public void Configure(EntityTypeBuilder<LichRanhGiangVien> builder)
    {
        builder.ToTable("lichranhgiangvien", table =>
            table.HasCheckConstraint(
                "ck_lichranh_thoigian",
                "ketthuc > batdau"));

        builder.HasKey(availability => availability.MaLichRanh);

        builder.Property(availability => availability.MaLichRanh)
            .HasColumnName("malichranh")
            .UseIdentityByDefaultColumn();

        builder.Property(availability => availability.MaGiangVien)
            .HasColumnName("magiangvien")
            .IsRequired();

        builder.Property(availability => availability.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.Property(availability => availability.BatDau)
            .HasColumnName("batdau")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(availability => availability.KetThuc)
            .HasColumnName("ketthuc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(availability => availability.GhiChu)
            .HasColumnName("ghichu")
            .HasMaxLength(250);

        builder.HasIndex(availability => new { availability.MaGiangVien, availability.MaDot })
            .HasDatabaseName("ix_lichranh_gv_dot");

        builder.HasOne(availability => availability.GiangVien)
            .WithMany(user => user.LichRanhGiangViens)
            .HasForeignKey(availability => availability.MaGiangVien)
            .HasConstraintName("lichranhgiangvien_magiangvien_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(availability => availability.DotDangKy)
            .WithMany(period => period.LichRanhGiangViens)
            .HasForeignKey(availability => availability.MaDot)
            .HasConstraintName("lichranhgiangvien_madot_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
