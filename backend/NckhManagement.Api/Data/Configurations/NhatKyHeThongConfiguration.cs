using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Data.Configurations;

public class NhatKyHeThongConfiguration : IEntityTypeConfiguration<NhatKyHeThong>
{
    public void Configure(EntityTypeBuilder<NhatKyHeThong> builder)
    {
        var allowedActions = string.Join(", ", HanhDongNhatKy.All.Select(action => $"'{action}'"));

        builder.ToTable("nhatkyhethong", table =>
            table.HasCheckConstraint(
                "ck_nhatkyhethong_hanhdong",
                $"hanhdong IN ({allowedActions})"));

        builder.HasKey(log => log.MaNhatKy);

        builder.Property(log => log.MaNhatKy)
            .HasColumnName("manhatky")
            .UseIdentityByDefaultColumn();

        builder.Property(log => log.MaNguoiDung)
            .HasColumnName("manguoidung");

        builder.Property(log => log.MaDeTai)
            .HasColumnName("madetai");

        builder.Property(log => log.HanhDong)
            .HasColumnName("hanhdong")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(log => log.LoaiThucThe)
            .HasColumnName("loaithucthe")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(log => log.MaThucThe)
            .HasColumnName("mathucthe");

        builder.Property(log => log.GiaTriCu)
            .HasColumnName("giatricu")
            .HasColumnType("jsonb");

        builder.Property(log => log.GiaTriMoi)
            .HasColumnName("giatrimoi")
            .HasColumnType("jsonb");

        builder.Property(log => log.LyDo)
            .HasColumnName("lydo")
            .HasColumnType("text");

        builder.Property(log => log.DiaChiIP)
            .HasColumnName("diachiip")
            .HasMaxLength(45);

        builder.Property(log => log.ThoiGian)
            .HasColumnName("thoigian")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne(log => log.NguoiDung)
            .WithMany(user => user.NhatKyHeThongs)
            .HasForeignKey(log => log.MaNguoiDung)
            .HasConstraintName("nhatkyhethong_manguoidung_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(log => log.DeTai)
            .WithMany(topic => topic.NhatKyHeThongs)
            .HasForeignKey(log => log.MaDeTai)
            .HasConstraintName("nhatkyhethong_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
