using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class CamDangKyConfiguration : IEntityTypeConfiguration<CamDangKy>
{
    public void Configure(EntityTypeBuilder<CamDangKy> builder)
    {
        builder.ToTable("camdangky", table =>
            table.HasCheckConstraint(
                "ck_camdangky_trangthai",
                "trangthai IN ('ChoHieuLuc', 'DangHieuLuc', 'HetHieuLuc', 'MienTru')"));

        builder.HasKey(ban => ban.MaCam);

        builder.Property(ban => ban.MaCam)
            .HasColumnName("macam")
            .UseIdentityAlwaysColumn();

        builder.Property(ban => ban.MaSinhVien)
            .HasColumnName("masinhvien")
            .IsRequired();

        builder.Property(ban => ban.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(ban => ban.MaDotPhatSinh)
            .HasColumnName("madotphatsinh")
            .IsRequired();

        builder.Property(ban => ban.MaDotBatDau)
            .HasColumnName("madotbatdau");

        builder.Property(ban => ban.SoDotBiCam)
            .HasColumnName("sodotbicam")
            .IsRequired();

        builder.Property(ban => ban.TrangThai)
            .HasColumnName("trangthai")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(ban => ban.MaNguoiMienTru)
            .HasColumnName("manguoimientru");

        builder.Property(ban => ban.LyDoMienTru)
            .HasColumnName("lydomientru")
            .HasColumnType("text");

        builder.Property(ban => ban.NgayMienTru)
            .HasColumnName("ngaymientru")
            .HasColumnType("timestamp with time zone");

        builder.Property(ban => ban.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(ban => ban.MaNghiemThu)
            .HasColumnName("manghiemthu")
            .IsRequired();

        builder.HasIndex(ban => ban.MaSinhVien)
        .HasDatabaseName("IX_camdangky_masinhvien");
        
        builder.HasIndex(ban => new { ban.MaSinhVien, ban.MaNghiemThu })
            .IsUnique();

        builder.HasOne(ban => ban.SinhVien)
            .WithMany(user => user.CamDangKySinhViens)
            .HasForeignKey(ban => ban.MaSinhVien)
            .HasConstraintName("fk_camdangky_sinhvien")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ban => ban.DeTai)
            .WithMany()
            .HasForeignKey(ban => ban.MaDeTai)
            .HasConstraintName("fk_camdangky_detai")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ban => ban.DotPhatSinh)
            .WithMany(period => period.CamDangKyDotPhatSinhs)
            .HasForeignKey(ban => ban.MaDotPhatSinh)
            .HasConstraintName("fk_camdangky_dot_phatsinh")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ban => ban.DotBatDau)
            .WithMany(period => period.CamDangKyDotBatDaus)
            .HasForeignKey(ban => ban.MaDotBatDau)
            .HasConstraintName("fk_camdangky_dot_batdau")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ban => ban.NguoiMienTru)
            .WithMany(user => user.CamDangKyMienTrus)
            .HasForeignKey(ban => ban.MaNguoiMienTru)
            .HasConstraintName("fk_camdangky_nguoimientru")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ban => ban.NghiemThu)
            .WithMany()
            .HasForeignKey(ban => ban.MaNghiemThu)
            .HasConstraintName("fk_camdangky_nghiemthu")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
