using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class BackfillScheduledTopicStatus : Migration
    {
        /// <summary>
        /// Chỉ sửa dữ liệu, không đổi cấu trúc. Trước khi có trạng thái DaXepLichBaoVe, duyệt lịch chính thức không đổi trạng thái đề tài,
        /// nên đề tài đã có lịch chính thức (chưa bảo vệ, chưa chốt điểm) vẫn nằm ở DuDieuKienBaoVe. Đưa chúng về đúng trạng thái.
        /// </summary>
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE detai
                   SET trangthai = 'DaXepLichBaoVe'
                 WHERE trangthai = 'DuDieuKienBaoVe'
                   AND NOT dahuy
                   AND EXISTS (SELECT 1 FROM lichbaove l
                                WHERE l.madetai = detai.madetai AND l.trangthai = 'ChinhThuc' AND l.ngaychotdiem IS NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE detai
                   SET trangthai = 'DuDieuKienBaoVe'
                 WHERE trangthai = 'DaXepLichBaoVe';
                """);
        }
    }
}
