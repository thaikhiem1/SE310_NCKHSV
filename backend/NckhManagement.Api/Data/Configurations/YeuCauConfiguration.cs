using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;
using NckhManagement.Api.Models.Enums;

namespace NckhManagement.Api.Data.Configurations;

public class YeuCauConfiguration : IEntityTypeConfiguration<YeuCau>
{
    public void Configure(EntityTypeBuilder<YeuCau> builder)
    {
        builder.ToTable("yeucau", table =>
            table.HasCheckConstraint(
                "ck_yeucau_trangthai",
                "trangthai IN ('ChoDuyet', 'DaDuyet', 'TuChoi', 'DaHuy')"));

        builder.HasKey(request => request.MaYeuCau);

        builder.Property(request => request.MaYeuCau)
            .HasColumnName("mayeucau")
            .UseIdentityByDefaultColumn();

        builder.Property(request => request.LoaiYeuCau)
            .HasColumnName("loaiyeucau")
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(request => request.MaDot)
            .HasColumnName("madot");

        builder.Property(request => request.MaDeTai)
            .HasColumnName("madetai");

        builder.Property(request => request.MaLichBaoVe)
            .HasColumnName("malichbaove");

        builder.Property(request => request.MaNguoiGui)
            .HasColumnName("manguoigui")
            .IsRequired();

        builder.Property(request => request.LyDo)
            .HasColumnName("lydo")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(request => request.NoiDungDeXuat)
            .HasColumnName("noidungdexuat")
            .HasColumnType("jsonb");

        builder.Property(request => request.TrangThai)
            .HasColumnName("trangthai")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(TrangThaiYeuCau.ChoDuyet)
            .IsRequired();

        builder.Property(request => request.MaNguoiDuyet)
            .HasColumnName("manguoiduyet");

        builder.Property(request => request.NgayGui)
            .HasColumnName("ngaygui")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(request => request.NgayDuyet)
            .HasColumnName("ngayduyet")
            .HasColumnType("timestamp with time zone");

        builder.Property(request => request.HanMoi)
            .HasColumnName("hanmoi")
            .HasColumnType("timestamp with time zone");

        builder.Property(request => request.GhiChuDuyet)
            .HasColumnName("ghichuduyet")
            .HasColumnType("text");

        builder.HasOne(request => request.DotDangKy)
            .WithMany(period => period.YeuCaus)
            .HasForeignKey(request => request.MaDot)
            .HasConstraintName("fk_yeucau_dotdangky")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(request => request.DeTai)
            .WithMany(topic => topic.YeuCaus)
            .HasForeignKey(request => request.MaDeTai)
            .HasConstraintName("fk_yeucau_detai")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(request => request.LichBaoVe)
            .WithMany(schedule => schedule.YeuCaus)
            .HasForeignKey(request => request.MaLichBaoVe)
            .HasConstraintName("fk_yeucau_lichbaove")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(request => request.NguoiGui)
            .WithMany(user => user.YeuCausDaGui)
            .HasForeignKey(request => request.MaNguoiGui)
            .HasConstraintName("fk_yeucau_nguoigui")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(request => request.NguoiDuyet)
            .WithMany(user => user.YeuCausDaDuyet)
            .HasForeignKey(request => request.MaNguoiDuyet)
            .HasConstraintName("fk_yeucau_nguoiduyet")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
