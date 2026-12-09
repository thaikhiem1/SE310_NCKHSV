using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class ChungNhanConfiguration : IEntityTypeConfiguration<ChungNhan>
{
    public void Configure(EntityTypeBuilder<ChungNhan> builder)
    {
        builder.ToTable("chungnhan", table =>
            table.HasCheckConstraint("ck_chungnhan_trangthai", "trangthai IN ('DaCap','ThuHoi','CapLai')"));

        builder.HasKey(certificate => certificate.MaChungNhan);
        builder.Property(certificate => certificate.MaChungNhan).HasColumnName("machungnhan").UseIdentityByDefaultColumn();
        builder.Property(certificate => certificate.MaDeTai).HasColumnName("madetai").IsRequired();
        builder.Property(certificate => certificate.SoHieu).HasColumnName("sohieu").HasMaxLength(50).IsRequired();
        builder.Property(certificate => certificate.MaNghiemThu).HasColumnName("manghiemthu").IsRequired();
        builder.Property(certificate => certificate.MaTaiLieu).HasColumnName("matailieu");
        builder.Property(certificate => certificate.NgayCap).HasColumnName("ngaycap").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();
        builder.Property(certificate => certificate.MaNguoiCap).HasColumnName("manguoicap").IsRequired();
        builder.Property(certificate => certificate.TrangThai).HasColumnName("trangthai").HasMaxLength(20).HasDefaultValue("DaCap").IsRequired();

        builder.HasIndex(certificate => certificate.SoHieu).IsUnique();
        builder.HasIndex(certificate => certificate.MaDeTai)
            .IsUnique().HasDatabaseName("ux_chungnhan_hieuluc").HasFilter("trangthai IN ('DaCap', 'CapLai')");

        builder.HasOne(certificate => certificate.DeTai).WithMany(topic => topic.ChungNhans)
            .HasForeignKey(certificate => certificate.MaDeTai).HasConstraintName("chungnhan_madetai_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(certificate => certificate.NghiemThu).WithMany(acceptance => acceptance.ChungNhans)
            .HasForeignKey(certificate => certificate.MaNghiemThu).HasConstraintName("chungnhan_manghiemthu_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(certificate => certificate.TaiLieu).WithMany(file => file.ChungNhans)
            .HasForeignKey(certificate => certificate.MaTaiLieu).HasConstraintName("chungnhan_matailieu_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(certificate => certificate.NguoiCap).WithMany(user => user.ChungNhansDaCap)
            .HasForeignKey(certificate => certificate.MaNguoiCap).HasConstraintName("chungnhan_manguoicap_fkey").OnDelete(DeleteBehavior.Restrict);
    }
}
