using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class LichSuCauHinhDotConfiguration : IEntityTypeConfiguration<LichSuCauHinhDot>
{
    public void Configure(EntityTypeBuilder<LichSuCauHinhDot> builder)
    {
        builder.ToTable("lichsucauhinhdot");

        builder.HasKey(history => history.MaLichSu);

        builder.Property(history => history.MaLichSu)
            .HasColumnName("malichsu")
            .UseIdentityByDefaultColumn();

        builder.Property(history => history.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.Property(history => history.MaYeuCau)
            .HasColumnName("mayeucau");

        builder.Property(history => history.MaNguoiThayDoi)
            .HasColumnName("manguoithaydoi")
            .IsRequired();

        builder.Property(history => history.PhienBan)
            .HasColumnName("phienban")
            .IsRequired();

        builder.Property(history => history.GiaTriCu)
            .HasColumnName("giatricu")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(history => history.GiaTriMoi)
            .HasColumnName("giatrimoi")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(history => history.LyDo)
            .HasColumnName("lydo")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(history => history.NgayThayDoi)
            .HasColumnName("ngaythaydoi")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasIndex(history => new { history.MaDot, history.PhienBan })
            .IsUnique()
            .HasDatabaseName("uq_lichsucauhinh");

        builder.HasOne(history => history.DotDangKy)
            .WithMany(period => period.LichSuCauHinhDots)
            .HasForeignKey(history => history.MaDot)
            .HasConstraintName("fk_lichsucauhinhdot_dotdangky")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(history => history.YeuCau)
            .WithMany(request => request.LichSuCauHinhDots)
            .HasForeignKey(history => history.MaYeuCau)
            .HasConstraintName("fk_lichsucauhinhdot_yeucau")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(history => history.NguoiThayDoi)
            .WithMany(user => user.LichSuCauHinhDots)
            .HasForeignKey(history => history.MaNguoiThayDoi)
            .HasConstraintName("fk_lichsucauhinhdot_nguoidung")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
