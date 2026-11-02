using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class BinhLuanConfiguration : IEntityTypeConfiguration<BinhLuan>
{
    public void Configure(EntityTypeBuilder<BinhLuan> builder)
    {
        builder.ToTable("binhluan", table =>
        {
            table.HasCheckConstraint(
                "ck_binhluan_doi_tuong",
                "matailieu IS NULL OR macongviec IS NULL");
            table.HasCheckConstraint(
                "ck_binhluan_an",
                "daan = FALSE OR (manguoian IS NOT NULL AND lydoan IS NOT NULL)");
        });

        builder.HasKey(comment => comment.MaBinhLuan);

        builder.Property(comment => comment.MaBinhLuan)
            .HasColumnName("mabinhluan")
            .UseIdentityByDefaultColumn();

        builder.Property(comment => comment.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(comment => comment.MaNguoiViet)
            .HasColumnName("manguoiviet")
            .IsRequired();

        builder.Property(comment => comment.MaTaiLieu)
            .HasColumnName("matailieu");

        builder.Property(comment => comment.MaCongViec)
            .HasColumnName("macongviec");

        builder.Property(comment => comment.MaBinhLuanCha)
            .HasColumnName("mabinhluancha");

        builder.Property(comment => comment.NoiDung)
            .HasColumnName("noidung")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(comment => comment.DaAn)
            .HasColumnName("daan")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(comment => comment.MaNguoiAn)
            .HasColumnName("manguoian");

        builder.Property(comment => comment.LyDoAn)
            .HasColumnName("lydoan")
            .HasColumnType("text");

        builder.Property(comment => comment.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne(comment => comment.DeTai)
            .WithMany()
            .HasForeignKey(comment => comment.MaDeTai)
            .HasConstraintName("binhluan_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(comment => comment.NguoiViet)
            .WithMany(user => user.BinhLuansDaViet)
            .HasForeignKey(comment => comment.MaNguoiViet)
            .HasConstraintName("binhluan_manguoiviet_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(comment => comment.TaiLieu)
            .WithMany()
            .HasForeignKey(comment => comment.MaTaiLieu)
            .HasConstraintName("binhluan_matailieu_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(comment => comment.CongViec)
            .WithMany()
            .HasForeignKey(comment => comment.MaCongViec)
            .HasConstraintName("binhluan_macongviec_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(comment => comment.BinhLuanCha)
            .WithMany(parent => parent.BinhLuanTraLoi)
            .HasForeignKey(comment => comment.MaBinhLuanCha)
            .HasConstraintName("binhluan_mabinhluancha_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(comment => comment.NguoiAn)
            .WithMany(user => user.BinhLuansDaAn)
            .HasForeignKey(comment => comment.MaNguoiAn)
            .HasConstraintName("binhluan_manguoian_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
