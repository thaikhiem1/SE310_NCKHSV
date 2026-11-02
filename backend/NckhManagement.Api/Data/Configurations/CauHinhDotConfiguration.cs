using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NckhManagement.Api.Models.Entities;

namespace NckhManagement.Api.Data.Configurations;

public class CauHinhDotConfiguration : IEntityTypeConfiguration<CauHinhDot>
{
    public void Configure(EntityTypeBuilder<CauHinhDot> builder)
    {
        builder.ToTable("cauhinhdot");

        builder.HasKey(configuration => configuration.MaCauHinh);

        builder.Property(configuration => configuration.MaCauHinh)
            .HasColumnName("macauhinh")
            .UseIdentityAlwaysColumn();

        builder.Property(configuration => configuration.MaDot)
            .HasColumnName("madot")
            .IsRequired();

        builder.HasIndex(configuration => configuration.MaDot)
            .IsUnique();

        builder.Property(configuration => configuration.SoTVToiThieu)
            .HasColumnName("sotvtoithieu")
            .IsRequired();

        builder.Property(configuration => configuration.SoTVToiDa)
            .HasColumnName("sotvtoida")
            .IsRequired();

        builder.Property(configuration => configuration.DieuKienTinChi)
            .HasColumnName("dieukientinchi")
            .IsRequired();

        builder.Property(configuration => configuration.SoDeTaiToiDaGVHD)
            .HasColumnName("sodetaitoidagvhd")
            .IsRequired();

        builder.Property(configuration => configuration.NguongTrungLapCanhBao)
            .HasColumnName("nguongtrunglapcanhbao")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(configuration => configuration.NguongTrungLapChan)
            .HasColumnName("nguongtrunglapchan")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(configuration => configuration.SoLanNopLaiBaoCao)
            .HasColumnName("solannoplaibaocao")
            .IsRequired();

        builder.Property(configuration => configuration.SoVongSuaDeCuong)
            .HasColumnName("sovongsuadecuong")
            .IsRequired();

        builder.Property(configuration => configuration.SoTVHoiDongToiThieu)
            .HasColumnName("sotvhoidongtoithieu")
            .IsRequired();

        builder.Property(configuration => configuration.NguongChenhLechDiem)
            .HasColumnName("nguongchenhlechdiem")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(configuration => configuration.SoLanBaoVeLaiToiDa)
            .HasColumnName("solanbaovelaitoida")
            .IsRequired();

        builder.Property(configuration => configuration.SoLanGiaHanHoSo)
            .HasColumnName("solangiahanhoso")
            .IsRequired();

        builder.Property(configuration => configuration.SoDotCamDangKy)
            .HasColumnName("sodotcamdangky")
            .IsRequired();

        builder.Property(configuration => configuration.BatBaoCaoGiuaKy)
            .HasColumnName("batbaocaogiuaky")
            .IsRequired();

        builder.Property(configuration => configuration.ChoPhepBoQuaBuocKanban)
            .HasColumnName("chophepboquabuockanban")
            .IsRequired();

        builder.Property(configuration => configuration.TrongSoGVHD)
            .HasColumnName("trongsogvhd")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(configuration => configuration.TrongSoGVPB)
            .HasColumnName("trongsogvpb")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(configuration => configuration.TrongSoHoiDong)
            .HasColumnName("trongsohoidong")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(configuration => configuration.DiemDat)
            .HasColumnName("diemdat")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(configuration => configuration.ThangXepLoai)
            .HasColumnName("thangxeploai")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(configuration => configuration.DanhMucHoSoBatBuoc)
            .HasColumnName("danhmuchosobatbuoc")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(configuration => configuration.NgayTao)
            .HasColumnName("ngaytao")
            .HasColumnType("timestamp with time zone")
            .IsRequired();

        builder.HasOne(configuration => configuration.DotDangKy)
            .WithOne(period => period.CauHinhDot)
            .HasForeignKey<CauHinhDot>(configuration => configuration.MaDot)
            .HasConstraintName("fk_cauhinhdot_dotdangky")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
