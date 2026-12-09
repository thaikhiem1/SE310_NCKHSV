using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class HoSoLuuTruConfiguration : IEntityTypeConfiguration<HoSoLuuTru>
{
    public void Configure(EntityTypeBuilder<HoSoLuuTru> builder)
    {
        builder.ToTable("hosoluutru", table =>
        {
            table.HasCheckConstraint("ck_hoso_lannop", "lannop >= 1");
            table.HasCheckConstraint("ck_hoso_solangiahan", "solangiahan >= 0");
            table.HasCheckConstraint("ck_hoso_trangthai",
                "trangthai IN ('ChoNop','DaNop','CanBoSung','DaXacNhanGVHD','DaKiemTra','QuaHan','HoanTat')");
        });

        builder.HasKey(file => file.MaHoSo);
        builder.Property(file => file.MaHoSo).HasColumnName("mahoso").UseIdentityByDefaultColumn();
        builder.Property(file => file.MaDeTai).HasColumnName("madetai").IsRequired();
        builder.Property(file => file.LanNop).HasColumnName("lannop").HasDefaultValue(1).IsRequired();
        builder.Property(file => file.TrangThai).HasColumnName("trangthai").HasMaxLength(25).HasDefaultValue("ChoNop").IsRequired();
        builder.Property(file => file.HanNop).HasColumnName("hannop").HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(file => file.SoLanGiaHan).HasColumnName("solangiahan").HasDefaultValue(0).IsRequired();
        builder.Property(file => file.HanNopMoi).HasColumnName("hannopmoi").HasColumnType("timestamp with time zone");
        builder.Property(file => file.MaNguoiXacNhanGVHD).HasColumnName("manguoixacnhangvhd");
        builder.Property(file => file.NgayXacNhanGVHD).HasColumnName("ngayxacnhangvhd").HasColumnType("timestamp with time zone");
        builder.Property(file => file.MaNguoiKiemTraKhoa).HasColumnName("manguoikiemtrakhoa");
        builder.Property(file => file.NgayKiemTraKhoa).HasColumnName("ngaykiemtrakhoa").HasColumnType("timestamp with time zone");
        builder.Property(file => file.TomTatKetQua).HasColumnName("tomtatketqua").HasColumnType("text");
        builder.Property(file => file.GhiChu).HasColumnName("ghichu").HasColumnType("text");
        builder.Property(file => file.NgayTao).HasColumnName("ngaytao").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();

        builder.HasIndex(file => new { file.MaDeTai, file.LanNop }).IsUnique().HasDatabaseName("uq_hoso_lannop");

        builder.HasOne(file => file.DeTai).WithMany(topic => topic.HoSoLuuTrus)
            .HasForeignKey(file => file.MaDeTai).HasConstraintName("hosoluutru_madetai_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(file => file.NguoiXacNhanGVHD).WithMany(user => user.HoSoLuuTrusDaXacNhanGVHD)
            .HasForeignKey(file => file.MaNguoiXacNhanGVHD).HasConstraintName("hosoluutru_manguoixacnhangvhd_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(file => file.NguoiKiemTraKhoa).WithMany(user => user.HoSoLuuTrusDaKiemTraKhoa)
            .HasForeignKey(file => file.MaNguoiKiemTraKhoa).HasConstraintName("hosoluutru_manguoikiemtrakhoa_fkey").OnDelete(DeleteBehavior.Restrict);
    }
}
