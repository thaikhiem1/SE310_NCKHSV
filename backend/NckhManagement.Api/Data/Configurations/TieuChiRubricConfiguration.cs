using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class TieuChiRubricConfiguration : IEntityTypeConfiguration<TieuChiRubric>
{
    public void Configure(EntityTypeBuilder<TieuChiRubric> builder)
    {
        builder.ToTable("tieuchirubric");

        builder.HasKey(criteria => criteria.MaTieuChi);

        builder.Property(criteria => criteria.MaTieuChi)
            .HasColumnName("matieuchi")
            .UseIdentityAlwaysColumn();

        builder.Property(criteria => criteria.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.Property(criteria => criteria.TenTieuChi)
            .HasColumnName("tentieuchi")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(criteria => criteria.TrongSo)
            .HasColumnName("trongso")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(criteria => criteria.NguongDiemLiet)
            .HasColumnName("nguongdiemliet")
            .HasPrecision(5, 2);

        builder.Property(criteria => criteria.ThuTu)
            .HasColumnName("thutu")
            .IsRequired();

        builder.HasOne(criteria => criteria.DotDangKy)
            .WithMany(period => period.TieuChiRubrics)
            .HasForeignKey(criteria => criteria.MaDot)
            .HasConstraintName("fk_tieuchirubric_dotdangky")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
