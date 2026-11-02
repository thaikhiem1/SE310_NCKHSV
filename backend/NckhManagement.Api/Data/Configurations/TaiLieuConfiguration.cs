using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class TaiLieuConfiguration : IEntityTypeConfiguration<TaiLieu>
{
    public void Configure(EntityTypeBuilder<TaiLieu> builder)
    {
        builder.ToTable("tailieu", table =>
        {
            table.HasCheckConstraint(
                "ck_tailieu_kieunguon",
                "kieunguon IN ('Tep', 'LienKet')");
            table.HasCheckConstraint(
                "ck_tailieu_phienban",
                "phienban >= 1");
        });

        builder.HasKey(document => document.MaTaiLieu);

        builder.Property(document => document.MaTaiLieu)
            .HasColumnName("matailieu")
            .UseIdentityByDefaultColumn();

        builder.Property(document => document.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(document => document.MaNguoiNop)
            .HasColumnName("manguoinop")
            .IsRequired();

        builder.Property(document => document.LoaiTaiLieu)
            .HasColumnName("loaitailieu")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(document => document.KieuNguon)
            .HasColumnName("kieunguon")
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(document => document.DuongDan)
            .HasColumnName("duongdan")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(document => document.PhienBan)
            .HasColumnName("phienban")
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(document => document.TrangThai)
            .HasColumnName("trangthai")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(document => document.QuaHan)
            .HasColumnName("quahan")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(document => document.Snapshot)
            .HasColumnName("snapshot")
            .HasColumnType("jsonb");

        builder.Property(document => document.GhiChu)
            .HasColumnName("ghichu")
            .HasColumnType("text");

        builder.Property(document => document.NgayNop)
            .HasColumnName("ngaynop")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(document => document.MaTaiLieuThayThe)
            .HasColumnName("matailieuthaythe");

        builder.HasOne(document => document.DeTai)
            .WithMany(topic => topic.TaiLieus)
            .HasForeignKey(document => document.MaDeTai)
            .HasConstraintName("tailieu_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(document => document.NguoiNop)
            .WithMany(user => user.TaiLieusDaNop)
            .HasForeignKey(document => document.MaNguoiNop)
            .HasConstraintName("tailieu_manguoinop_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(document => document.TaiLieuThayThe)
            .WithMany(document => document.TaiLieusThayThe)
            .HasForeignKey(document => document.MaTaiLieuThayThe)
            .HasConstraintName("tailieu_matailieuthaythe_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
