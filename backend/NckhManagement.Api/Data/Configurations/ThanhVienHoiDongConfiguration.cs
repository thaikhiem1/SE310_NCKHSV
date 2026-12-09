using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class ThanhVienHoiDongConfiguration : IEntityTypeConfiguration<ThanhVienHoiDong>
{
    public void Configure(EntityTypeBuilder<ThanhVienHoiDong> builder)
    {
        builder.ToTable("thanhvienhoidong", table =>
            table.HasCheckConstraint(
                "ck_thanhvienhoidong_loaivaitro",
                "loaivaitro IN ('ChuTich', 'ThuKy', 'UyVien')"));

        builder.HasKey(member => new { member.MaHoiDong, member.MaGiangVien });

        builder.Property(member => member.MaHoiDong)
            .HasColumnName("mahoidong")
            .IsRequired();

        builder.Property(member => member.MaGiangVien)
            .HasColumnName("magiangvien")
            .IsRequired();

        builder.Property(member => member.LoaiVaiTro)
            .HasColumnName("loaivaitro")
            .HasConversion<string>()
            .HasMaxLength(15)
            .IsRequired();

        builder.HasOne(member => member.HoiDong)
            .WithMany(council => council.ThanhVienHoiDongs)
            .HasForeignKey(member => member.MaHoiDong)
            .HasConstraintName("thanhvienhoidong_mahoidong_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(member => member.GiangVien)
            .WithMany(user => user.ThanhVienHoiDongs)
            .HasForeignKey(member => member.MaGiangVien)
            .HasConstraintName("thanhvienhoidong_magiangvien_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
