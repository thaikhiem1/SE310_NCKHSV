using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class VaiTroGiangVienConfiguration : IEntityTypeConfiguration<VaiTroGiangVien>
{
    public void Configure(EntityTypeBuilder<VaiTroGiangVien> builder)
    {
        builder.ToTable("vaitrogiangvien", table =>
        {
            table.HasCheckConstraint(
                "ck_vaitrogiangvien_loai",
                "loaivaitro IN ('GVHD', 'GVPB')");
            table.HasCheckConstraint(
                "ck_vaitrogiangvien_giaidoan",
                "giaidoanphancong IN ('HuongDan', 'PhanBienDeCuong', 'ChamBaoCao')");
            table.HasCheckConstraint(
                "ck_vaitro_giaidoan",
                "(loaivaitro = 'GVHD' AND giaidoanphancong = 'HuongDan') OR " +
                "(loaivaitro = 'GVPB' AND giaidoanphancong IN ('PhanBienDeCuong', 'ChamBaoCao'))");
        });

        builder.HasKey(assignment => assignment.MaVaiTro);

        // Giữ chỉ mục thường theo đề tài (đã có từ trước) và thêm ràng buộc: mỗi đề tài chỉ có một GVPB đang hiệu lực.
        // Hai chỉ mục cùng cột nên phải đặt tên riêng, nếu không EF gộp thành một.
        builder.HasIndex(assignment => assignment.MaDeTai, "IX_vaitrogiangvien_madetai");
        builder.HasIndex(assignment => assignment.MaDeTai, "uq_vaitrogiangvien_gvpb_hieuluc")
            .IsUnique()
            .HasFilter("loaivaitro = 'GVPB' AND ngayketthuc IS NULL");

        builder.Property(assignment => assignment.MaVaiTro)
            .HasColumnName("mavaitro")
            .UseIdentityByDefaultColumn();

        builder.Property(assignment => assignment.MaDeTai)
            .HasColumnName("madetai")
            .IsRequired();

        builder.Property(assignment => assignment.MaGiangVien)
            .HasColumnName("magiangvien")
            .IsRequired();

        builder.Property(assignment => assignment.LoaiVaiTro)
            .HasColumnName("loaivaitro")
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(assignment => assignment.GiaiDoanPhanCong)
            .HasColumnName("giaidoanphancong")
            .HasConversion<string>()
            .HasMaxLength(25)
            .IsRequired();

        builder.Property(assignment => assignment.MaNguoiPhanCong)
            .HasColumnName("manguoiphancong")
            .IsRequired();

        builder.Property(assignment => assignment.NgayPhanCong)
            .HasColumnName("ngayphancong")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(assignment => assignment.NgayKetThuc)
            .HasColumnName("ngayketthuc")
            .HasColumnType("timestamp with time zone");

        builder.Property(assignment => assignment.LyDoThayDoi)
            .HasColumnName("lydothaydoi")
            .HasColumnType("text");

        builder.HasOne(assignment => assignment.DeTai)
            .WithMany(topic => topic.VaiTroGiangViens)
            .HasForeignKey(assignment => assignment.MaDeTai)
            .HasConstraintName("vaitrogiangvien_madetai_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(assignment => assignment.GiangVien)
            .WithMany(user => user.VaiTroGiangViens)
            .HasForeignKey(assignment => assignment.MaGiangVien)
            .HasConstraintName("vaitrogiangvien_magiangvien_fkey")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(assignment => assignment.NguoiPhanCong)
            .WithMany(user => user.VaiTroGiangVienDaPhanCong)
            .HasForeignKey(assignment => assignment.MaNguoiPhanCong)
            .HasConstraintName("vaitrogiangvien_manguoiphancong_fkey")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
