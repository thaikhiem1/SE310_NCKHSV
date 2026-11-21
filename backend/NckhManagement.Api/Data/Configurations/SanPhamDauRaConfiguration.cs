using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class SanPhamDauRaConfiguration : IEntityTypeConfiguration<SanPhamDauRa>
{
    public void Configure(EntityTypeBuilder<SanPhamDauRa> builder)
    {
        builder.ToTable("sanphamdaura");
        builder.HasKey(output => output.MaSanPham);
        builder.Property(output => output.MaSanPham).HasColumnName("masanpham").UseIdentityByDefaultColumn();
        builder.Property(output => output.MaDeTai).HasColumnName("madetai").IsRequired();
        builder.Property(output => output.TenSanPham).HasColumnName("tensanpham").HasMaxLength(250).IsRequired();
        builder.Property(output => output.LoaiSanPham).HasColumnName("loaisanpham").HasMaxLength(30).IsRequired();
        builder.Property(output => output.MoTa).HasColumnName("mota").HasColumnType("text");
        builder.Property(output => output.MaTaiLieu).HasColumnName("matailieu");
        builder.Property(output => output.NgayKhaiBao).HasColumnName("ngaykhaibao").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();

        builder.HasOne(output => output.DeTai).WithMany(topic => topic.SanPhamDauRas)
            .HasForeignKey(output => output.MaDeTai).HasConstraintName("sanphamdaura_madetai_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(output => output.TaiLieu).WithMany(file => file.SanPhamDauRas)
            .HasForeignKey(output => output.MaTaiLieu).HasConstraintName("sanphamdaura_matailieu_fkey").OnDelete(DeleteBehavior.Restrict);
    }
}
