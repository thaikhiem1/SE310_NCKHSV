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
