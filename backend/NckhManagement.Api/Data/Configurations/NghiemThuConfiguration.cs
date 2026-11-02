using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class NghiemThuConfiguration : IEntityTypeConfiguration<NghiemThu>
{
    public void Configure(EntityTypeBuilder<NghiemThu> builder)
    {
        builder.ToTable("nghiemthu", table =>
        {
            table.HasCheckConstraint(
                "ck_nghiemthu_ketqua",
                "ketqua IN ('Dat', 'KhongDat')");
            table.HasCheckConstraint(
                "ck_nghiemthu_nguyennhan",
                "nguyennhankhongdat IN ('KhongDatSauPhucKhao', 'QuaHanChinhSua', 'QuaHanNopHoSo', 'KhoaNghiemThuKhongDat')");
            table.HasCheckConstraint(
                "ck_nghiemthu_lannghiemthu",
                "lannghiemthu >= 1");
            table.HasCheckConstraint(
                "ck_nghiemthu_khongdat",
                "ketqua = 'Dat' OR (lydokhongdat IS NOT NULL AND nguyennhankhongdat IS NOT NULL)");
        });

        builder.HasKey(acceptance => acceptance.MaNghiemThu);

        builder.Property(acceptance => acceptance.MaNghiemThu)
            .HasColumnName("manghiemthu")
            .UseIdentityByDefaultColumn();

        builder.Property(acceptance => acceptance.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(acceptance => acceptance.LanNghiemThu)
            .HasColumnName("lannghiemthu")
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(acceptance => acceptance.KetQua)
            .HasColumnName("ketqua")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(acceptance => acceptance.MaNguoiDanhGia)
            .HasColumnName("manguoidanhgia");

        builder.Property(acceptance => acceptance.LyDoKhongDat)
            .HasColumnName("lydokhongdat")
            .HasColumnType("text");

        builder.Property(acceptance => acceptance.NguyenNhanKhongDat)
            .HasColumnName("nguyennhankhongdat")
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(acceptance => acceptance.NhanXet)
            .HasColumnName("nhanxet")
            .HasColumnType("text");

        builder.Property(acceptance => acceptance.MaBienBan)
            .HasColumnName("mabienban");

        builder.Property(acceptance => acceptance.NgayDanhGia)
            .HasColumnName("ngaydanhgia")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(acceptance => acceptance.NgayChot)
            .HasColumnName("ngaychot")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(acceptance => new { acceptance.MaDeTai, acceptance.LanNghiemThu })
            .IsUnique()
            .HasDatabaseName("uq_nghiemthu");

        builder.HasOne(acceptance => acceptance.DeTai)
            .WithMany(topic => topic.NghiemThus)
            .HasForeignKey(acceptance => acceptance.MaDeTai)
            .HasConstraintName("nghiemthu_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(acceptance => acceptance.NguoiDanhGia)
            .WithMany(user => user.NghiemThusDaDanhGia)
            .HasForeignKey(acceptance => acceptance.MaNguoiDanhGia)
            .HasConstraintName("nghiemthu_manguoidanhgia_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(acceptance => acceptance.BienBan)
            .WithMany()
            .HasForeignKey(acceptance => acceptance.MaBienBan)
            .HasConstraintName("nghiemthu_mabienban_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
