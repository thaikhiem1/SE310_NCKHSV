using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class LichBaoVeConfiguration : IEntityTypeConfiguration<LichBaoVe>
{
    public void Configure(EntityTypeBuilder<LichBaoVe> builder)
    {
        builder.ToTable("lichbaove", table =>
        {
            table.HasCheckConstraint(
                "ck_lichbaove_lanbaove",
                "lanbaove >= 1");
            table.HasCheckConstraint(
                "ck_lichbaove_ketluan",
                "ketluan IN ('Dat', 'DatCoChinhSua', 'KhongDat')");
        });

        builder.HasKey(schedule => schedule.MaLich);

        builder.Property(schedule => schedule.MaLich)
            .HasColumnName("malich")
            .UseIdentityByDefaultColumn();

        builder.Property(schedule => schedule.MaHoiDong)
            .HasColumnName("mahoidong")
            .IsRequired();

        builder.Property(schedule => schedule.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(schedule => schedule.MaPhong)
            .HasColumnName("maphong");

        builder.Property(schedule => schedule.LanBaoVe)
            .HasColumnName("lanbaove")
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(schedule => schedule.PhongBaoVe)
            .HasColumnName("phongbaove")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(schedule => schedule.ThoiGianBatDau)
            .HasColumnName("thoigianbatdau")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(schedule => schedule.ThoiGianKetThuc)
            .HasColumnName("thoigianketthuc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(schedule => schedule.TrangThai)
            .HasColumnName("trangthai")
            .HasMaxLength(20)
            .HasDefaultValue("DuKien")
            .IsRequired();

        builder.Property(schedule => schedule.PhienBan)
            .HasColumnName("phienban")
            .HasDefaultValue(1)
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(schedule => schedule.KetLuan)
            .HasColumnName("ketluan")
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(schedule => schedule.NoiDungCanChinhSua)
            .HasColumnName("noidungcanchinhsua")
            .HasColumnType("text");

        builder.Property(schedule => schedule.HanChinhSua)
            .HasColumnName("hanchinhsua")
            .HasColumnType("timestamp with time zone");

        builder.Property(schedule => schedule.MaNguoiXacNhanChinhSua)
            .HasColumnName("manguoixacnhanchinhsua");

        builder.Property(schedule => schedule.NgayXacNhanChinhSua)
            .HasColumnName("ngayxacnhanchinhsua")
            .HasColumnType("timestamp with time zone");

        builder.Property(schedule => schedule.MaNguoiChotDiem)
            .HasColumnName("manguoichotdiem");

        builder.Property(schedule => schedule.NgayChotDiem)
            .HasColumnName("ngaychotdiem")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(schedule => new { schedule.MaDeTai, schedule.LanBaoVe })
            .IsUnique()
            .HasDatabaseName("uq_lich_detai_lan");
        builder.HasIndex(schedule => new { schedule.MaPhong, schedule.ThoiGianBatDau })
            .HasDatabaseName("ix_lichbaove_phong_batdau");

        builder.HasOne(schedule => schedule.HoiDong)
            .WithMany(council => council.LichBaoVes)
            .HasForeignKey(schedule => schedule.MaHoiDong)
            .HasConstraintName("lichbaove_mahoidong_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(schedule => schedule.DeTai)
            .WithMany(topic => topic.LichBaoVes)
            .HasForeignKey(schedule => schedule.MaDeTai)
            .HasConstraintName("lichbaove_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(schedule => schedule.Phong)
            .WithMany(room => room.LichBaoVes)
            .HasForeignKey(schedule => schedule.MaPhong)
            .HasConstraintName("lichbaove_maphong_fkey")
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(schedule => schedule.NguoiXacNhanChinhSua)
            .WithMany(user => user.LichBaoVesXacNhanChinhSua)
            .HasForeignKey(schedule => schedule.MaNguoiXacNhanChinhSua)
            .HasConstraintName("lichbaove_manguoixacnhanchinhsua_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(schedule => schedule.NguoiChotDiem)
            .WithMany(user => user.LichBaoVesChotDiem)
            .HasForeignKey(schedule => schedule.MaNguoiChotDiem)
            .HasConstraintName("lichbaove_manguoichotdiem_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
