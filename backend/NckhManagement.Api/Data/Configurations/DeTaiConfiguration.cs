using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Data.Configurations;

public class DeTaiConfiguration : IEntityTypeConfiguration<DeTai>
{
    public void Configure(EntityTypeBuilder<DeTai> builder)
    {
        builder.ToTable("detai", table =>
        {
            table.HasCheckConstraint(
                "ck_detai_nguondexuat",
                "nguondexuat IN ('GV_DeXuat', 'SV_DeXuat')");
            table.HasCheckConstraint(
                "ck_detai_diemtong",
                "diemtong BETWEEN 0 AND 10");
            table.HasCheckConstraint(
                "ck_detai_luutru",
                "daluutru = FALSE OR ngayluutru IS NOT NULL");
            table.HasCheckConstraint(
                "ck_detai_trangthaiduyet",
                "trangthaiduyet IN ('ChoDuyet', 'DaDuyet', 'TuChoi')");
            table.HasCheckConstraint(
                "ck_detai_huy",
                "dahuy = (ngayhuy IS NOT NULL)");
        });

        builder.HasKey(topic => topic.MaDeTai);

        builder.Property(topic => topic.MaDeTai)
            .HasColumnName("madetai")
            .UseIdentityByDefaultColumn();

        builder.Property(topic => topic.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.Property(topic => topic.TenDeTai)
            .HasColumnName("tendetai")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(topic => topic.MoTa)
            .HasColumnName("mota")
            .HasColumnType("text");

        builder.Property(topic => topic.MucTieu)
            .HasColumnName("muctieu")
            .HasColumnType("text");

        builder.Property(topic => topic.NguonDeXuat)
            .HasColumnName("nguondexuat")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(topic => topic.MaNguoiTao)
            .HasColumnName("manguoitao")
            .IsRequired();

        builder.Property(topic => topic.TrangThai)
            .HasColumnName("trangthai")
            .HasMaxLength(40)
            .HasDefaultValue("ChoGVHDXacNhan")
            .IsRequired();

        builder.Property(topic => topic.KhoaNhomVaGVHD)
            .HasColumnName("khoanhomvagvhd")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(topic => topic.KhoaTenDeTai)
            .HasColumnName("khoatendetai")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(topic => topic.NgayCNDTXacNhan)
            .HasColumnName("ngaycndtxacnhan")
            .HasColumnType("timestamp with time zone");

        builder.Property(topic => topic.NgayGVHDXacNhan)
            .HasColumnName("ngaygvhdxacnhan")
            .HasColumnType("timestamp with time zone");

        builder.Property(topic => topic.DiemTong)
            .HasColumnName("diemtong")
            .HasPrecision(5, 2);

        builder.Property(topic => topic.XepLoai)
            .HasColumnName("xeploai")
            .HasMaxLength(20);

        builder.Property(topic => topic.NgayCongBo)
            .HasColumnName("ngaycongbo")
            .HasColumnType("timestamp with time zone");

        builder.Property(topic => topic.TrangThaiDuyet)
            .HasColumnName("trangthaiduyet")
            .HasMaxLength(20)
            .HasDefaultValue(TrangThaiDuyetDeTai.ChoDuyet)
            .IsRequired();

        builder.Property(topic => topic.DaHuy)
            .HasColumnName("dahuy")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(topic => topic.NgayHuy)
            .HasColumnName("ngayhuy")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(topic => new { topic.TrangThaiDuyet, topic.MaDot })
            .HasDatabaseName("ix_detai_madot_trangthaiduyet")
            .HasFilter("dahuy = false");

        builder.Property(topic => topic.DaLuuTru)
            .HasColumnName("daluutru")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(topic => topic.NgayLuuTru)
            .HasColumnName("ngayluutru")
            .HasColumnType("timestamp with time zone");

        builder.Property(topic => topic.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(topic => topic.NgayCapNhat)
            .HasColumnName("ngaycapnhat")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne(topic => topic.DotDangKy)
            .WithMany(period => period.DeTais)
            .HasForeignKey(topic => topic.MaDot)
            .HasConstraintName("detai_madot_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(topic => topic.NguoiTao)
            .WithMany(user => user.DeTaisDaTao)
            .HasForeignKey(topic => topic.MaNguoiTao)
            .HasConstraintName("detai_manguoitao_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
