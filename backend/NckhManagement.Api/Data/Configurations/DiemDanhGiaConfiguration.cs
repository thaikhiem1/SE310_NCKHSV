using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class DiemDanhGiaConfiguration : IEntityTypeConfiguration<DiemDanhGia>
{
    public void Configure(EntityTypeBuilder<DiemDanhGia> builder)
    {
        builder.ToTable("diemdanhgia", table =>
        {
            table.HasCheckConstraint(
                "ck_diem_loai",
                "loaidiem IN ('DiemGVHD', 'DiemGVPB', 'DiemHoiDong')");
            table.HasCheckConstraint(
                "ck_diem_diemso",
                "diemso BETWEEN 0 AND 10");
            table.HasCheckConstraint(
                "ck_diem_malich",
                "(loaidiem = 'DiemHoiDong' AND malich IS NOT NULL) OR (loaidiem <> 'DiemHoiDong' AND malich IS NULL)");
            table.HasCheckConstraint(
                "ck_diem_liet",
                "diemliet = FALSE OR lydodiemliet IS NOT NULL");
        });

        builder.HasKey(score => score.MaDiem);

        builder.Property(score => score.MaDiem)
            .HasColumnName("madiem")
            .UseIdentityByDefaultColumn();

        builder.Property(score => score.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(score => score.MaNguoiCham)
            .HasColumnName("manguoicham")
            .IsRequired();

        builder.Property(score => score.MaLich)
            .HasColumnName("malich");

        builder.Property(score => score.LoaiDiem)
            .HasColumnName("loaidiem")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(score => score.DiemSo)
            .HasColumnName("diemso")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(score => score.DiemLiet)
            .HasColumnName("diemliet")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(score => score.LyDoDiemLiet)
            .HasColumnName("lydodiemliet")
            .HasColumnType("text");

        builder.Property(score => score.NhanXet)
            .HasColumnName("nhanxet")
            .HasColumnType("text");

        builder.Property(score => score.ThoiGianNhap)
            .HasColumnName("thoigiannhap")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(score => score.ThoiGianChot)
            .HasColumnName("thoigianchot")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(score => new { score.MaDeTai, score.LoaiDiem })
            .IsUnique()
            .HasDatabaseName("ux_diem_gv_mot_lan")
            .HasFilter("loaidiem IN ('DiemGVHD', 'DiemGVPB')");

        builder.HasIndex(score => new { score.MaLich, score.MaNguoiCham })
            .IsUnique()
            .HasDatabaseName("ux_diem_hd_moi_nguoi")
            .HasFilter("loaidiem = 'DiemHoiDong'");

        builder.HasOne(score => score.DeTai)
            .WithMany(topic => topic.DiemDanhGias)
            .HasForeignKey(score => score.MaDeTai)
            .HasConstraintName("diemdanhgia_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(score => score.NguoiCham)
            .WithMany(user => user.DiemDanhGiasDaCham)
            .HasForeignKey(score => score.MaNguoiCham)
            .HasConstraintName("diemdanhgia_manguoicham_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(score => score.LichBaoVe)
            .WithMany(schedule => schedule.DiemDanhGias)
            .HasForeignKey(score => score.MaLich)
            .HasConstraintName("diemdanhgia_malich_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
