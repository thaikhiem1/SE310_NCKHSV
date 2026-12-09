using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class MauThongBaoConfiguration : IEntityTypeConfiguration<MauThongBao>
{
    public void Configure(EntityTypeBuilder<MauThongBao> builder)
    {
        builder.ToTable("mauthongbao", table =>
            table.HasCheckConstraint(
                "ck_mauthongbao_kenhgui",
                "kenhgui IN ('TrongHeThong', 'Email', 'ZaloZNS')"));

        builder.HasKey(template => template.MaMau);

        builder.Property(template => template.MaMau)
            .HasColumnName("mamau")
            .UseIdentityByDefaultColumn();

        builder.Property(template => template.LoaiThongBao)
            .HasColumnName("loaithongbao")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(template => template.KenhGui)
            .HasColumnName("kenhgui")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(template => template.TieuDeMau)
            .HasColumnName("tieudemau")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(template => template.NoiDungMau)
            .HasColumnName("noidungmau")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(template => template.Bat)
            .HasColumnName("bat")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(template => template.MaNguoiCapNhat)
            .HasColumnName("manguoicapnhat");

        builder.Property(template => template.NgayCapNhat)
            .HasColumnName("ngaycapnhat")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasIndex(template => new { template.LoaiThongBao, template.KenhGui })
            .IsUnique()
            .HasDatabaseName("uq_mau");

        builder.HasIndex(template => new { template.MaMau, template.LoaiThongBao, template.KenhGui })
            .IsUnique()
            .HasDatabaseName("uq_mau_khoa");

        builder.HasOne(template => template.NguoiCapNhat)
            .WithMany(user => user.MauThongBaosCapNhat)
            .HasForeignKey(template => template.MaNguoiCapNhat)
            .HasConstraintName("mauthongbao_manguoicapnhat_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
