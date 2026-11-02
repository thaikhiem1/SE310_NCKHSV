using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Data.Configurations;

public class CongViecConfiguration : IEntityTypeConfiguration<CongViec>
{
    public void Configure(EntityTypeBuilder<CongViec> builder)
    {
        builder.ToTable("congviec", table =>
            table.HasCheckConstraint(
                "ck_congviec_trangthai",
                "trangthai IN ('CanLam', 'DangLam', 'ChoDuyet', 'HoanThanh')"));

        builder.HasKey(task => task.MaCongViec);

        builder.Property(task => task.MaCongViec)
            .HasColumnName("macongviec")
            .UseIdentityByDefaultColumn();

        builder.Property(task => task.MaGiaiDoan)
            .HasColumnName("magiaidoan")
            .IsRequired();

        builder.Property(task => task.MaNguoiNhan)
            .HasColumnName("manguoinhan");

        builder.Property(task => task.TieuDe)
            .HasColumnName("tieude")
            .HasMaxLength(250)
            .IsRequired();

        builder.Property(task => task.MoTa)
            .HasColumnName("mota")
            .HasColumnType("text");

        builder.Property(task => task.TrangThai)
            .HasColumnName("trangthai")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(TrangThaiCongViec.CanLam)
            .IsRequired();

        builder.Property(task => task.HanChot)
            .HasColumnName("hanchot")
            .HasColumnType("timestamp with time zone");

        builder.Property(task => task.DaXoa)
            .HasColumnName("daxoa")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(task => task.MaNguoiTao)
            .HasColumnName("manguoitao")
            .IsRequired();

        builder.Property(task => task.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(task => task.NgayCapNhat)
            .HasColumnName("ngaycapnhat")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne(task => task.GiaiDoan)
            .WithMany(phase => phase.CongViecs)
            .HasForeignKey(task => task.MaGiaiDoan)
            .HasConstraintName("congviec_magiaidoan_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(task => task.NguoiNhan)
            .WithMany(user => user.CongViecsDuocGiao)
            .HasForeignKey(task => task.MaNguoiNhan)
            .HasConstraintName("congviec_manguoinhan_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(task => task.NguoiTao)
            .WithMany(user => user.CongViecsDaTao)
            .HasForeignKey(task => task.MaNguoiTao)
            .HasConstraintName("congviec_manguoitao_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
