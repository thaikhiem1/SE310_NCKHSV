using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class KhungPhongBaoVeConfiguration : IEntityTypeConfiguration<KhungPhongBaoVe>
{
    public void Configure(EntityTypeBuilder<KhungPhongBaoVe> builder)
    {
        builder.ToTable("khungphongbaove", table =>
            table.HasCheckConstraint("ck_khungphongbaove_thoigian", "ketthuc > batdau"));
        builder.HasKey(x => x.MaKhung);
        builder.Property(x => x.MaKhung).HasColumnName("makhung").UseIdentityByDefaultColumn();
        builder.Property(x => x.MaDot).HasColumnName("madot").IsRequired();
        builder.Property(x => x.MaPhong).HasColumnName("maphong").IsRequired();
        builder.Property(x => x.BatDau).HasColumnName("batdau")
            .HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.KetThuc).HasColumnName("ketthuc")
            .HasColumnType("timestamp with time zone").IsRequired();
        builder.HasIndex(x => new { x.MaDot, x.MaPhong, x.BatDau }).IsUnique()
            .HasDatabaseName("uq_khungphong_dot_phong_batdau");
        builder.HasIndex(x => new { x.MaDot, x.BatDau })
            .HasDatabaseName("ix_khungphong_dot_batdau");
        builder.HasOne(x => x.DotDangKy).WithMany(x => x.KhungPhongBaoVes)
            .HasForeignKey(x => x.MaDot).HasConstraintName("khungphongbaove_madot_fkey")
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.PhongBaoVe).WithMany(x => x.KhungPhongBaoVes)
            .HasForeignKey(x => x.MaPhong).HasConstraintName("khungphongbaove_maphong_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
