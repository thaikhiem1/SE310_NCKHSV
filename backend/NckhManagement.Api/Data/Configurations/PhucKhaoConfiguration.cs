using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class PhucKhaoConfiguration : IEntityTypeConfiguration<PhucKhao>
{
    public void Configure(EntityTypeBuilder<PhucKhao> builder)
    {
        builder.ToTable("phuckhao", table =>
        {
            table.HasCheckConstraint(
                "ck_phuckhao_doi_tuong",
                "madiem IS NOT NULL OR matonghop IS NOT NULL");
            table.HasCheckConstraint(
                "ck_phuckhao_diemmoi",
                "ketqua IS DISTINCT FROM 'DieuChinh' OR diemmoi IS NOT NULL");
            table.HasCheckConstraint(
                "ck_phuckhao_ketqua",
                "ketqua IS NULL OR ketqua IN ('GiuNguyen', 'DieuChinh')");
        });

        builder.HasKey(appeal => appeal.MaPhucKhao);

        builder.Property(appeal => appeal.MaPhucKhao)
            .HasColumnName("maphuckhao")
            .UseIdentityByDefaultColumn();
        builder.Property(appeal => appeal.MaDeTai).HasColumnName("madetai").IsRequired();
        builder.Property(appeal => appeal.MaDiem).HasColumnName("madiem");
        builder.Property(appeal => appeal.MaTongHop).HasColumnName("matonghop");
        builder.Property(appeal => appeal.MaNguoiGui).HasColumnName("manguoigui").IsRequired();
        builder.Property(appeal => appeal.LyDo).HasColumnName("lydo").HasColumnType("text").IsRequired();
        builder.Property(appeal => appeal.MinhChung).HasColumnName("minhchung").HasMaxLength(1000);
        builder.Property(appeal => appeal.TrangThai).HasColumnName("trangthai").HasMaxLength(20).HasDefaultValue("ChoXuLy").IsRequired();
        builder.Property(appeal => appeal.MaNguoiDuocChuyen).HasColumnName("manguoiduocchuyen");
        builder.Property(appeal => appeal.PhanHoi).HasColumnName("phanhoi").HasColumnType("text");
        builder.Property(appeal => appeal.KetQua).HasColumnName("ketqua").HasMaxLength(20);
        builder.Property(appeal => appeal.MaNguoiXuLy).HasColumnName("manguoixuly");
        builder.Property(appeal => appeal.NgayGui).HasColumnName("ngaygui").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()").IsRequired();
        builder.Property(appeal => appeal.NgayXuLy).HasColumnName("ngayxuly").HasColumnType("timestamp with time zone");
        builder.Property(appeal => appeal.DiemCu).HasColumnName("diemcu").HasPrecision(5, 2).IsRequired();
        builder.Property(appeal => appeal.DiemMoi).HasColumnName("diemmoi").HasPrecision(5, 2);

        builder.HasOne(appeal => appeal.DeTai).WithMany(topic => topic.PhucKhaos)
            .HasForeignKey(appeal => appeal.MaDeTai).HasConstraintName("phuckhao_madetai_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(appeal => appeal.DiemDanhGia).WithMany(score => score.PhucKhaos)
            .HasForeignKey(appeal => appeal.MaDiem).HasConstraintName("phuckhao_madiem_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(appeal => appeal.TongHopDiem).WithMany(summary => summary.PhucKhaos)
            .HasForeignKey(appeal => appeal.MaTongHop).HasConstraintName("phuckhao_matonghop_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(appeal => appeal.NguoiGui).WithMany(user => user.PhucKhaosDaGui)
            .HasForeignKey(appeal => appeal.MaNguoiGui).HasConstraintName("phuckhao_manguoigui_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(appeal => appeal.NguoiDuocChuyen).WithMany(user => user.PhucKhaosDuocChuyenDen)
            .HasForeignKey(appeal => appeal.MaNguoiDuocChuyen).HasConstraintName("phuckhao_manguoiduocchuyen_fkey").OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(appeal => appeal.NguoiXuLy).WithMany(user => user.PhucKhaosDaXuLy)
            .HasForeignKey(appeal => appeal.MaNguoiXuLy).HasConstraintName("phuckhao_manguoixuly_fkey").OnDelete(DeleteBehavior.Restrict);
    }
}
