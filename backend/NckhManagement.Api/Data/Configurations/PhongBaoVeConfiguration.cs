using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class PhongBaoVeConfiguration : IEntityTypeConfiguration<PhongBaoVe>
{
    public void Configure(EntityTypeBuilder<PhongBaoVe> builder)
    {
        builder.ToTable("phongbaove", table =>
            table.HasCheckConstraint("ck_phongbaove_succhua", "succhua IS NULL OR succhua > 0"));
        builder.HasKey(x => x.MaPhong);
        builder.Property(x => x.MaPhong).HasColumnName("maphong").UseIdentityByDefaultColumn();
        builder.Property(x => x.TenPhong).HasColumnName("tenphong").HasMaxLength(100).IsRequired();
        builder.Property(x => x.SucChua).HasColumnName("succhua");
        builder.Property(x => x.HoatDong).HasColumnName("hoatdong").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.GhiChu).HasColumnName("ghichu").HasMaxLength(500);
        builder.HasIndex(x => x.TenPhong).IsUnique().HasDatabaseName("uq_phongbaove_tenphong");
    }
}
