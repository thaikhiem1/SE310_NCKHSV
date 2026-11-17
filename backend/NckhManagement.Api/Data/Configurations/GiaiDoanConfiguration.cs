using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Data.Configurations;

public class GiaiDoanConfiguration : IEntityTypeConfiguration<GiaiDoan>
{
    public void Configure(EntityTypeBuilder<GiaiDoan> builder)
    {
        builder.ToTable("giaidoan", table =>
        {
            table.HasCheckConstraint(
                "ck_giaidoan_loaigiaidoan",
                "loaigiaidoan IN ('Sprint', 'Milestone')");
            table.HasCheckConstraint(
                "ck_giaidoan_thoigian",
                "ngayketthuc > ngaybatdau");
            table.HasCheckConstraint(
                "ck_giaidoan_trangthai",
                "(loaigiaidoan = 'Sprint' AND trangthai IN ('ChuaBatDau', 'DangChay', 'DaKetThuc')) OR " +
                "(loaigiaidoan = 'Milestone' AND trangthai IN ('Mo', 'DaChot'))");
            table.HasCheckConstraint(
                "ck_giaidoan_cha",
                "magiaidoancha IS NULL OR (loaigiaidoan = 'Sprint' AND magiaidoancha <> magiaidoan)");
        });

        builder.HasKey(phase => phase.MaGiaiDoan);

        builder.Property(phase => phase.MaGiaiDoan)
            .HasColumnName("magiaidoan")
            .UseIdentityByDefaultColumn();

        builder.Property(phase => phase.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(phase => phase.TenGiaiDoan)
            .HasColumnName("tengiaidoan")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(phase => phase.LoaiGiaiDoan)
            .HasColumnName("loaigiaidoan")
            .HasConversion<string>()
            .HasMaxLength(10)
            .HasDefaultValue(LoaiGiaiDoan.Sprint)
            .IsRequired();

        builder.Property(phase => phase.NgayBatDau)
            .HasColumnName("ngaybatdau")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(phase => phase.NgayKetThuc)
            .HasColumnName("ngayketthuc")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.Property(phase => phase.MaNguoiTao)
            .HasColumnName("manguoitao")
            .IsRequired();

        builder.Property(phase => phase.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(phase => phase.MaGiaiDoanCha)
            .HasColumnName("magiaidoancha");

        builder.Property(phase => phase.TrangThai)
            .HasColumnName("trangthai")
            .HasMaxLength(20)
            .HasDefaultValue(TrangThaiGiaiDoan.ChuaBatDau)
            .IsRequired();

        builder.Property(phase => phase.DaXoa)
            .HasColumnName("daxoa")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(phase => phase.NgayXoa)
            .HasColumnName("ngayxoa")
            .HasColumnType("timestamp with time zone");

        // Mỗi đề tài chỉ có một sprint đang chạy tại một thời điểm.
        builder.HasIndex(phase => phase.MaDeTai).HasDatabaseName("IX_giaidoan_madetai");

        // Chỉ mục có tên riêng để không thay thế chỉ mục thường của khóa ngoại madetai.
        builder.HasIndex(phase => phase.MaDeTai, "uq_giaidoan_sprint_dangchay")
            .IsUnique()
            .HasFilter("trangthai = 'DangChay' AND daxoa = FALSE");

        builder.HasIndex(phase => phase.MaGiaiDoanCha)
            .HasDatabaseName("ix_giaidoan_magiaidoancha");

        builder.HasOne(phase => phase.GiaiDoanCha)
            .WithMany(phase => phase.GiaiDoansCon)
            .HasForeignKey(phase => phase.MaGiaiDoanCha)
            .HasConstraintName("giaidoan_magiaidoancha_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(phase => phase.DeTai)
            .WithMany(topic => topic.GiaiDoans)
            .HasForeignKey(phase => phase.MaDeTai)
            .HasConstraintName("giaidoan_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(phase => phase.NguoiTao)
            .WithMany(user => user.GiaiDoansDaTao)
            .HasForeignKey(phase => phase.MaNguoiTao)
            .HasConstraintName("giaidoan_manguoitao_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
