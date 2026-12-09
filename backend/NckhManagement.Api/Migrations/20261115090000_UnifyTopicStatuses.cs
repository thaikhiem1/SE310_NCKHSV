using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NckhManagement.Api.Data;

#nullable disable

namespace NckhManagement.Api.Migrations;

/// <summary>
/// Thống nhất bộ trạng thái đề tài (xem TrangThaiDeTai), chuyển dữ liệu cũ của hai luồng nhóm/đề xuất và Khoa duyệt,
/// bỏ dòng GVHD mà GV đăng đề tài đã tạo sớm (nay chỉ tạo khi có nhóm đăng ký).
/// </summary>
[DbContext(typeof(AppDbContext))]
[Migration("20261115090000_UnifyTopicStatuses")]
public sealed class UnifyTopicStatuses : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            -- GVHD từ chối đề tài GV đăng (trạng thái cũ): trả đề tài về danh mục, giải phóng nhóm, kết thúc dòng GVHD.
            UPDATE nhomsinhvien n SET madetai = NULL
            FROM detai d
            WHERE n.madetai = d.madetai AND d.trangthai = 'GVHDTuChoi' AND d.nguondexuat = 'GV_DeXuat';

            UPDATE vaitrogiangvien v SET ngayketthuc = now(), lydothaydoi = 'GVHD từ chối (chuyển đổi trạng thái)'
            FROM detai d
            WHERE v.madetai = d.madetai AND v.ngayketthuc IS NULL AND v.loaivaitro = 'GVHD'
              AND d.trangthai = 'GVHDTuChoi';

            UPDATE detai SET trangthai = CASE trangthai
                WHEN 'ChoGVHDXacNhan' THEN 'ChoGVHD'
                WHEN 'ChoKhoaDuyet' THEN 'ChoKhoa'
                WHEN 'KhoaYeuCauSua' THEN 'CanSuaDeXuat'
                WHEN 'DaDuyet' THEN 'ChoNopDeCuong'
                WHEN 'DaKhoiTao' THEN 'ChoNopDeCuong'
                WHEN 'TuChoi' THEN 'BiTuChoi'
                WHEN 'GVHDTuChoi' THEN CASE WHEN nguondexuat = 'GV_DeXuat' THEN 'GVDang' ELSE 'BiTuChoi' END
                WHEN 'DaCongBo' THEN 'GVDang'
                WHEN 'CongBo' THEN 'GVDang'
                ELSE trangthai END
            WHERE trangthai IN ('ChoGVHDXacNhan', 'ChoKhoaDuyet', 'KhoaYeuCauSua', 'DaDuyet', 'DaKhoiTao',
                                'TuChoi', 'GVHDTuChoi', 'DaCongBo', 'CongBo');

            -- GV đăng đề tài chưa có nhóm thì chưa có GVHD: xóa dòng GVHD tạo sớm (chưa từng tính hạn mức).
            DELETE FROM vaitrogiangvien v
            USING detai d
            WHERE v.madetai = d.madetai AND v.loaivaitro = 'GVHD' AND v.ngayketthuc IS NULL
              AND d.nguondexuat = 'GV_DeXuat' AND d.trangthai = 'GVDang'
              AND NOT EXISTS (SELECT 1 FROM nhomsinhvien n WHERE n.madetai = d.madetai AND NOT n.daxoa);

            ALTER TABLE detai ALTER COLUMN trangthai SET DEFAULT 'GVDang';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("ALTER TABLE detai ALTER COLUMN trangthai SET DEFAULT 'ChoGVHDXacNhan';");
    }
}
