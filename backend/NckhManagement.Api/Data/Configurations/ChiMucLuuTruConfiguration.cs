using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public sealed class ChiMucLuuTruConfiguration : IEntityTypeConfiguration<ChiMucLuuTru>
{
    public void Configure(EntityTypeBuilder<ChiMucLuuTru> builder)
    {
        builder.ToTable("chimucluutru");
        builder.HasKey(x => x.MaDeTai);
        builder.Property(x => x.MaDeTai).HasColumnName("madetai").ValueGeneratedNever();
        builder.Property(x => x.LinhVuc).HasColumnName("linhvuc").HasMaxLength(150).IsRequired();
        builder.Property(x => x.TuKhoa).HasColumnName("tukhoa").HasMaxLength(500).IsRequired();
        builder.Property(x => x.NgayCapNhat).HasColumnName("ngaycapnhat").HasColumnType("timestamp with time zone");
        builder.HasOne(x => x.DeTai).WithOne().HasForeignKey<ChiMucLuuTru>(x => x.MaDeTai)
            .HasConstraintName("chimucluutru_madetai_fkey").OnDelete(DeleteBehavior.Restrict);
    }
}
