using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class TongHopDiemConfiguration : IEntityTypeConfiguration<TongHopDiem>
{
    public void Configure(EntityTypeBuilder<TongHopDiem> builder)
    {
        builder.ToTable("tonghopdiem", table =>
        {
            table.HasCheckConstraint(
                "ck_tonghop_lanbaove",
                "lanbaove >= 1");
            table.HasCheckConstraint(
                "ck_tonghop_diemgvhd",
                "diemgvhd IS NULL OR diemgvhd BETWEEN 0 AND 10");
            table.HasCheckConstraint(
                "ck_tonghop_diemgvpb",
                "diemgvpb IS NULL OR diemgvpb BETWEEN 0 AND 10");
            table.HasCheckConstraint(
                "ck_tonghop_diemhoidong",
                "diemhoidong IS NULL OR diemhoidong BETWEEN 0 AND 10");
            table.HasCheckConstraint(
                "ck_tonghop_diemtong",
                "diemtong IS NULL OR diemtong BETWEEN 0 AND 10");
            table.HasCheckConstraint(
                "ck_tonghop_ketluan",
                "ketluanhd IS NULL OR ketluanhd IN ('Dat', 'DatCoChinhSua', 'KhongDat')");
            table.HasCheckConstraint(
                "ck_tonghop_ketquacuoi",
                "ketquacuoi IS NULL OR ketquacuoi IN ('Dat', 'KhongDat')");
            table.HasCheckConstraint(
                "ck_tonghop_trangthai",
                "trangthai IN ('Nhap', 'DaTinh', 'DaCongBo', 'DaDieuChinh')");
        });

        builder.HasKey(summary => summary.MaTongHop);

        builder.Property(summary => summary.MaTongHop)
            .HasColumnName("matonghop")
            .UseIdentityByDefaultColumn();

        builder.Property(summary => summary.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(summary => summary.LanBaoVe)
            .HasColumnName("lanbaove")
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(summary => summary.DiemGVHD)
            .HasColumnName("diemgvhd")
            .HasPrecision(5, 2);

        builder.Property(summary => summary.DiemGVPB)
            .HasColumnName("diemgvpb")
            .HasPrecision(5, 2);

        builder.Property(summary => summary.DiemHoiDong)
            .HasColumnName("diemhoidong")
            .HasPrecision(5, 2);

        builder.Property(summary => summary.DiemTong)
            .HasColumnName("diemtong")
            .HasPrecision(5, 2);

        builder.Property(summary => summary.XepLoai)
            .HasColumnName("xeploai")
            .HasMaxLength(20);

        builder.Property(summary => summary.KetLuanHD)
            .HasColumnName("ketluanhd")
            .HasMaxLength(20);

        builder.Property(summary => summary.KetQuaCuoi)
            .HasColumnName("ketquacuoi")
            .HasMaxLength(10);

        builder.Property(summary => summary.TrangThai)
            .HasColumnName("trangthai")
            .HasMaxLength(15)
            .HasDefaultValue("Nhap")
            .IsRequired();

        builder.Property(summary => summary.MaNguoiCongBo)
            .HasColumnName("manguoicongbo");

        builder.Property(summary => summary.NgayTinh)
            .HasColumnName("ngaytinh")
            .HasColumnType("timestamp with time zone");

        builder.Property(summary => summary.NgayCongBo)
            .HasColumnName("ngaycongbo")
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(summary => new { summary.MaDeTai, summary.LanBaoVe })
            .IsUnique()
            .HasDatabaseName("uq_tonghop");

        builder.HasOne(summary => summary.DeTai)
            .WithMany(topic => topic.TongHopDiems)
            .HasForeignKey(summary => summary.MaDeTai)
            .HasConstraintName("tonghopdiem_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(summary => summary.NguoiCongBo)
            .WithMany(user => user.TongHopDiemsDaCongBo)
            .HasForeignKey(summary => summary.MaNguoiCongBo)
            .HasConstraintName("tonghopdiem_manguoicongbo_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
