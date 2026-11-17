using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NckhManagement.Api.Data;

#nullable disable

namespace NckhManagement.Api.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261112154830_MigrateTopicLifecycle")]
public sealed class MigrateTopicLifecycle : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF NOT EXISTS (
                    SELECT 1 FROM information_schema.columns
                    WHERE table_schema = current_schema()
                      AND table_name = 'detai' AND column_name = 'trangthaiduyet'
                ) THEN
                    RAISE EXCEPTION 'Cannot migrate topic lifecycle: detai.trangthaiduyet is missing. Restore or reconcile the original approval data first.';
                END IF;

                IF EXISTS (
                    SELECT 1 FROM detai d
                    JOIN nguoidung u ON u.manguoidung = d.manguoitao
                    WHERE d.trangthaiduyet = 'TuChoi'
                      AND u.vairohethong NOT IN ('GiangVien', 'SinhVien')
                ) THEN
                    RAISE EXCEPTION 'Cannot migrate rejected topics: a creator is neither GiangVien nor SinhVien.';
                END IF;

                UPDATE detai d
                SET trangthai = CASE
                    WHEN d.trangthaiduyet = 'TuChoi' AND u.vairohethong = 'GiangVien' THEN 'GVDang'
                    WHEN d.trangthaiduyet = 'TuChoi' AND u.vairohethong = 'SinhVien' THEN 'BiTuChoi'
                    WHEN d.nguondexuat = 'GV_DeXuat' AND d.trangthai = 'DaGVHDXacNhan'
                         AND EXISTS (SELECT 1 FROM nhomsinhvien n WHERE n.madetai = d.madetai AND NOT n.daxoa) THEN 'ChoGVHD'
                    WHEN d.nguondexuat = 'GV_DeXuat' AND d.trangthai = 'DaGVHDXacNhan' THEN 'GVDang'
                    WHEN d.nguondexuat = 'SV_DeXuat' AND d.trangthai = 'ChoGVHDXacNhan' THEN 'ChoGVHD'
                    ELSE d.trangthai
                END
                FROM nguoidung u
                WHERE u.manguoidung = d.manguoitao;
            END $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("Topic lifecycle migration cannot reconstruct the original statuses. Restore a backup to roll back.");
    }
}
