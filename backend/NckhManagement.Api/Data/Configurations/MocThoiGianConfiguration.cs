using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class MocThoiGianConfiguration : IEntityTypeConfiguration<MocThoiGian>
{
    public void Configure(EntityTypeBuilder<MocThoiGian> builder)
    {
        builder.ToTable("mocthoigian");

        builder.HasKey(milestone => milestone.MaMoc);

        builder.Property(milestone => milestone.MaMoc)
            .HasColumnName("mamoc")
            .UseIdentityAlwaysColumn();

        builder.Property(milestone => milestone.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.Property(milestone => milestone.LoaiMoc)
            .HasColumnName("loaimoc")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(milestone => milestone.TenMoc)
            .HasColumnName("tenmoc")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(milestone => milestone.HanChot)
            .HasColumnName("hanchot")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(milestone => milestone.BatBuoc)
            .HasColumnName("batbuoc")
            .IsRequired();

        builder.Property(milestone => milestone.ThoiGianBatDau)
            .HasColumnName("thoigianbatdau")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(milestone => milestone.MaDot)
        .HasDatabaseName("IX_mocthoigian_madot");

        builder.HasIndex(milestone => new { milestone.MaDot, milestone.LoaiMoc })
            .IsUnique();

        builder.HasOne(milestone => milestone.DotDangKy)
            .WithMany(period => period.MocThoiGians)
            .HasForeignKey(milestone => milestone.MaDot)
            .HasConstraintName("fk_mocthoigian_dotdangky")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
