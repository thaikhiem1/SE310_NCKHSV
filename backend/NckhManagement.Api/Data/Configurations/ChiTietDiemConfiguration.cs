using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class ChiTietDiemConfiguration : IEntityTypeConfiguration<ChiTietDiem>
{
    public void Configure(EntityTypeBuilder<ChiTietDiem> builder)
    {
        builder.ToTable("chitietdiem", table =>
            table.HasCheckConstraint(
                "ck_chitietdiem_diem",
                "diem BETWEEN 0 AND 10"));

        builder.HasKey(detail => new { detail.MaDiem, detail.MaTieuChi });

        builder.Property(detail => detail.MaDiem)
            .HasColumnName("madiem")
            .IsRequired();

        builder.Property(detail => detail.MaTieuChi)
            .HasColumnName("matieuchi")
            .IsRequired();

        builder.Property(detail => detail.Diem)
            .HasColumnName("diem")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(detail => detail.NhanXet)
            .HasColumnName("nhanxet")
            .HasColumnType("text");

        builder.HasOne(detail => detail.DiemDanhGia)
            .WithMany(score => score.ChiTietDiems)
            .HasForeignKey(detail => detail.MaDiem)
            .HasConstraintName("chitietdiem_madiem_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(detail => detail.TieuChiRubric)
            .WithMany(criteria => criteria.ChiTietDiems)
            .HasForeignKey(detail => detail.MaTieuChi)
            .HasConstraintName("chitietdiem_matieuchi_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
