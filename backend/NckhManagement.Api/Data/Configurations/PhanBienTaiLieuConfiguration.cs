using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class PhanBienTaiLieuConfiguration : IEntityTypeConfiguration<PhanBienTaiLieu>
{
    public void Configure(EntityTypeBuilder<PhanBienTaiLieu> builder)
    {
        builder.ToTable("phanbientailieu", table =>
        {
            table.HasCheckConstraint(
                "ck_phanbientailieu_buocduyet",
                "buocduyet IN ('GVHDKiemTra', 'GVPBPhanBien', 'KhoaXacNhan', 'GVHDDuyetGiuaKy', 'GVHDDuyetCuoiKy')");
            table.HasCheckConstraint(
                "ck_phanbientailieu_ketqua",
                "ketqua IN ('Dat', 'YeuCauSua', 'KhongDat', 'Duyet', 'TuChoi')");
            table.HasCheckConstraint(
                "ck_phanbientailieu_sovong",
                "sovong >= 1");
        });

        builder.HasKey(review => review.MaPhanBien);

        builder.Property(review => review.MaPhanBien)
            .HasColumnName("maphanbien")
            .UseIdentityByDefaultColumn();

        builder.Property(review => review.MaTaiLieu)
            .HasColumnName("matailieu")
            .IsRequired();

        builder.Property(review => review.MaNguoiPhanBien)
            .HasColumnName("manguoiphanbien")
            .IsRequired();

        builder.Property(review => review.BuocDuyet)
            .HasColumnName("buocduyet")
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(review => review.SoVong)
            .HasColumnName("sovong")
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(review => review.KetQua)
            .HasColumnName("ketqua")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(review => review.NhanXet)
            .HasColumnName("nhanxet")
            .HasColumnType("text");

        builder.Property(review => review.ThoiGian)
            .HasColumnName("thoigian")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne(review => review.TaiLieu)
            .WithMany(document => document.PhanBienTaiLieus)
            .HasForeignKey(review => review.MaTaiLieu)
            .HasConstraintName("phanbientailieu_matailieu_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(review => review.NguoiPhanBien)
            .WithMany(user => user.PhanBienTaiLieus)
            .HasForeignKey(review => review.MaNguoiPhanBien)
            .HasConstraintName("phanbientailieu_manguoiphanbien_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
