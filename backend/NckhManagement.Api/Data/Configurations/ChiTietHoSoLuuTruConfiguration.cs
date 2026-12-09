using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class ChiTietHoSoLuuTruConfiguration : IEntityTypeConfiguration<ChiTietHoSoLuuTru>
{
    public void Configure(EntityTypeBuilder<ChiTietHoSoLuuTru> builder)
    {
        builder.ToTable("chitiethosoluutru");
        builder.HasKey(detail => new { detail.MaHoSo, detail.MaTaiLieu });
        builder.Property(detail => detail.MaHoSo).HasColumnName("mahoso").IsRequired();
        builder.Property(detail => detail.MaTaiLieu).HasColumnName("matailieu").IsRequired();
        builder.Property(detail => detail.LoaiHoSo).HasColumnName("loaihoso").HasMaxLength(30).IsRequired();
        builder.Property(detail => detail.BatBuoc).HasColumnName("batbuoc").HasDefaultValue(true).IsRequired();
        builder.Property(detail => detail.TrangThaiKiemTra).HasColumnName("trangthaikiemtra").HasMaxLength(20).HasDefaultValue("ChoKiemTra").IsRequired();
        builder.Property(detail => detail.GhiChu).HasColumnName("ghichu").HasColumnType("text");

        builder.HasOne(detail => detail.HoSoLuuTru).WithMany(file => file.ChiTietHoSos)
            .HasForeignKey(detail => detail.MaHoSo).HasConstraintName("chitiethoso_mahoso_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(detail => detail.TaiLieu).WithMany(file => file.ChiTietHoSoLuuTrus)
            .HasForeignKey(detail => detail.MaTaiLieu).HasConstraintName("chitiethoso_matailieu_fkey").OnDelete(DeleteBehavior.Restrict);
    }
}
