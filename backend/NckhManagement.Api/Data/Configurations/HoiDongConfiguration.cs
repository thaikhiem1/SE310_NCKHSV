using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class HoiDongConfiguration : IEntityTypeConfiguration<HoiDong>
{
    public void Configure(EntityTypeBuilder<HoiDong> builder)
    {
        builder.ToTable("hoidong");

        builder.HasKey(council => council.MaHoiDong);

        builder.Property(council => council.MaHoiDong)
            .HasColumnName("mahoidong")
            .UseIdentityByDefaultColumn();

        builder.Property(council => council.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.Property(council => council.TenHoiDong)
            .HasColumnName("tenhoidong")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(council => council.TrangThai)
            .HasColumnName("trangthai")
            .HasMaxLength(20)
            .HasDefaultValue("Nhap")
            .IsRequired();

        builder.Property(council => council.MaNguoiTao)
            .HasColumnName("manguoitao")
            .IsRequired();

        builder.Property(council => council.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne(council => council.DotDangKy)
            .WithMany(period => period.HoiDongs)
            .HasForeignKey(council => council.MaDot)
            .HasConstraintName("hoidong_madot_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(council => council.NguoiTao)
            .WithMany(user => user.HoiDongsDaTao)
            .HasForeignKey(council => council.MaNguoiTao)
            .HasConstraintName("hoidong_manguoitao_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
