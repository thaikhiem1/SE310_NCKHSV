using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class ThanhVienNhomConfiguration : IEntityTypeConfiguration<ThanhVienNhom>
{
    public void Configure(EntityTypeBuilder<ThanhVienNhom> builder)
    {
        builder.ToTable("thanhviennhom", table =>
            table.HasCheckConstraint(
                "ck_thanhviennhom_trangthai",
                "trangthai IN ('ChoXacNhan', 'DaVao', 'DaRoi', 'TuChoi')"));

        builder.HasKey(member => member.MaThanhVien);

        builder.Property(member => member.MaThanhVien)
            .HasColumnName("mathanhvien")
            .UseIdentityByDefaultColumn();

        builder.Property(member => member.MaNhom)
            .HasColumnName("manhom")
            .IsRequired();

        builder.Property(member => member.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.Property(member => member.MaSinhVien)
            .HasColumnName("masinhvien")
            .IsRequired();

        builder.Property(member => member.TrangThai)
            .HasColumnName("trangthai")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(member => member.NgayMoi)
            .HasColumnName("ngaymoi")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(member => member.NgayThamGia)
            .HasColumnName("ngaythamgia")
            .HasColumnType("timestamp with time zone");

        builder.Property(member => member.NgayRoi)
            .HasColumnName("ngayroi")
            .HasColumnType("timestamp with time zone");

        builder.Property(member => member.MaNguoiMoi)
            .HasColumnName("manguoimoi");

        builder.Property(member => member.MaNguoiDuyetRoi)
            .HasColumnName("manguoiduyetroi");

        builder.HasOne(member => member.NhomSinhVien)
            .WithMany(group => group.ThanhVienNhoms)
            .HasForeignKey(member => new { member.MaNhom, member.MaDot })
            .HasPrincipalKey(group => new { group.MaNhom, group.MaDot })
            .HasConstraintName("fk_tvn_nhom_dot")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(member => member.SinhVien)
            .WithMany(user => user.ThanhVienNhoms)
            .HasForeignKey(member => member.MaSinhVien)
            .HasConstraintName("thanhviennhom_masinhvien_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(member => member.NguoiMoi)
            .WithMany(user => user.ThanhVienNhomsDaMoi)
            .HasForeignKey(member => member.MaNguoiMoi)
            .HasConstraintName("thanhviennhom_manguoimoi_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(member => member.NguoiDuyetRoi)
            .WithMany(user => user.ThanhVienNhomsDaDuyetRoi)
            .HasForeignKey(member => member.MaNguoiDuyetRoi)
            .HasConstraintName("thanhviennhom_manguoiduyetroi_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(member => new { member.MaSinhVien, member.MaDot })
            .IsUnique()
            .HasDatabaseName("ux_tvn_mot_nhom_moi_dot")
            .HasFilter("\"trangthai\" = 'DaVao'");

        builder.HasIndex(member => new { member.MaNhom, member.MaSinhVien })
            .IsUnique()
            .HasDatabaseName("ux_tvn_khong_moi_trung")
            .HasFilter("\"trangthai\" IN ('ChoXacNhan', 'DaVao')");
    }
}
