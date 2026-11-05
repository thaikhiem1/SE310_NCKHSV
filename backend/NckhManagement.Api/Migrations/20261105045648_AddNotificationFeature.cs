using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_thongbao_manguoidung",
                table: "thongbao");

            migrationBuilder.AddColumn<string>(
                name: "loigui",
                table: "thongbao",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "mamau",
                table: "thongbao",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "masukien",
                table: "thongbao",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_thongbao_hopthu",
                table: "thongbao",
                columns: new[] { "manguoidung", "dadoc", "ngaytao" });

            migrationBuilder.CreateIndex(
                name: "IX_thongbao_mamau",
                table: "thongbao",
                column: "mamau");

            migrationBuilder.CreateIndex(
                name: "uq_thongbao_sukien_nguoinhan_kenh",
                table: "thongbao",
                columns: new[] { "masukien", "manguoidung", "kenhgui" },
                unique: true,
                filter: "masukien IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_thongbao_mauthongbao_mamau",
                table: "thongbao",
                column: "mamau",
                principalTable: "mauthongbao",
                principalColumn: "mamau",
                onDelete: ReferentialAction.Restrict);

            // Các bảng đã có trong InitialCreate. Chỉ seed mẫu, giữ mẫu người dùng đã tạo.
            migrationBuilder.Sql("""
                INSERT INTO mauthongbao (loaithongbao, kenhgui, tieudemau, noidungmau, bat, ngaycapnhat)
                SELECT t.loai, c.kenh, t.tieude, t.noidung, true, now()
                FROM (VALUES
                  ('CAP_NHAT_DE_TAI', 'Cập nhật đề tài {TenDeTai}', 'Xin chào {TenNguoiNhan}, đề tài {TenDeTai} có cập nhật: {NoiDungCapNhat}.'),
                  ('DOT_KICH_HOAT', 'Đợt {TenDot} đã được kích hoạt', 'Xin chào {TenNguoiNhan}, đợt {TenDot} đã được kích hoạt.'),
                  ('CAU_HINH_THAY_DOI', 'Thay đổi cấu hình đợt {TenDot}', 'Xin chào {TenNguoiNhan}, cấu hình đợt {TenDot} đã thay đổi: {NoiDungThayDoi}.'),
                  ('NHAC_HAN_T7', 'Đề tài {TenDeTai}: còn 7 ngày', 'Xin chào {TenNguoiNhan}, hạn xử lý đề tài {TenDeTai} là {ThoiGianKetThuc}. Còn 7 ngày.'),
                  ('NHAC_HAN_T3', 'Đề tài {TenDeTai}: còn 3 ngày', 'Xin chào {TenNguoiNhan}, hạn xử lý đề tài {TenDeTai} là {ThoiGianKetThuc}. Còn 3 ngày.'),
                  ('NHAC_HAN_T1', 'Đề tài {TenDeTai}: còn 1 ngày', 'Xin chào {TenNguoiNhan}, hạn xử lý đề tài {TenDeTai} là {ThoiGianKetThuc}. Còn 1 ngày.'),
                  ('QUA_HAN', 'Đề tài {TenDeTai} đã quá hạn', 'Xin chào {TenNguoiNhan}, đề tài {TenDeTai} đã quá hạn {ThoiGianKetThuc}. Vui lòng kiểm tra.')
                ) AS t(loai, tieude, noidung)
                CROSS JOIN (VALUES ('TrongHeThong'), ('Email'), ('ZaloZNS')) AS c(kenh)
                ON CONFLICT (loaithongbao, kenhgui) DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Giữ các mẫu seed vì có thể đã được người dùng chỉnh sửa; schema gốc vẫn hỗ trợ.

            migrationBuilder.DropForeignKey(
                name: "FK_thongbao_mauthongbao_mamau",
                table: "thongbao");

            migrationBuilder.DropIndex(
                name: "ix_thongbao_hopthu",
                table: "thongbao");

            migrationBuilder.DropIndex(
                name: "IX_thongbao_mamau",
                table: "thongbao");

            migrationBuilder.DropIndex(
                name: "uq_thongbao_sukien_nguoinhan_kenh",
                table: "thongbao");

            migrationBuilder.DropColumn(
                name: "loigui",
                table: "thongbao");

            migrationBuilder.DropColumn(
                name: "mamau",
                table: "thongbao");

            migrationBuilder.DropColumn(
                name: "masukien",
                table: "thongbao");

            migrationBuilder.CreateIndex(
                name: "IX_thongbao_manguoidung",
                table: "thongbao",
                column: "manguoidung");
        }
    }
}
