using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class PhienBanDeTaiConfiguration : IEntityTypeConfiguration<PhienBanDeTai>
{
    public void Configure(EntityTypeBuilder<PhienBanDeTai> builder)
    {
        builder.ToTable("phienbandetai", table =>
            table.HasCheckConstraint(
                "ck_phienbandetai_sophienban",
                "sophienban >= 1"));

        builder.HasKey(version => version.MaPhienBan);

        builder.Property(version => version.MaPhienBan)
            .HasColumnName("maphienban")
            .UseIdentityByDefaultColumn();

        builder.Property(version => version.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(version => version.SoPhienBan)
            .HasColumnName("sophienban")
            .IsRequired();

        builder.Property(version => version.TenDeTai)
            .HasColumnName("tendetai")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(version => version.MoTa)
            .HasColumnName("mota")
            .HasColumnType("text");

        builder.Property(version => version.MucTieu)
            .HasColumnName("muctieu")
            .HasColumnType("text");

        builder.Property(version => version.MaNguoiSua)
            .HasColumnName("manguoisua")
            .IsRequired();

        builder.Property(version => version.LyDoSua)
            .HasColumnName("lydosua")
            .HasColumnType("text");

        builder.Property(version => version.NgaySua)
            .HasColumnName("ngaysua")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(version => version.TyLeTrungLapCaoNhat)
            .HasColumnName("tyletrunglapcaonhat")
            .HasPrecision(5, 2);

        builder.Property(version => version.GiaiTrinhTrungLap)
            .HasColumnName("giaitrinhtrunglap")
            .HasColumnType("text");

        builder.Property(version => version.LyDoGVChapNhan)
            .HasColumnName("lydogvchapnhan")
            .HasColumnType("text");

        builder.Property(version => version.ChiTietTrungLap)
            .HasColumnName("chitiettrunglap")
            .HasColumnType("jsonb");

        builder.HasIndex(version => new { version.MaDeTai, version.SoPhienBan })
            .IsUnique()
            .HasDatabaseName("uq_phienban");

        builder.HasOne(version => version.DeTai)
            .WithMany(topic => topic.PhienBanDeTais)
            .HasForeignKey(version => version.MaDeTai)
            .HasConstraintName("phienbandetai_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(version => version.NguoiSua)
            .WithMany(user => user.PhienBanDeTaisDaSua)
            .HasForeignKey(version => version.MaNguoiSua)
            .HasConstraintName("phienbandetai_manguoisua_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
