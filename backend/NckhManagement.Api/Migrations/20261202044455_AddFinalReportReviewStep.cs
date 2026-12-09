using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFinalReportReviewStep : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_phanbientailieu_buocduyet",
                table: "phanbientailieu");

            migrationBuilder.AddCheckConstraint(
                name: "ck_phanbientailieu_buocduyet",
                table: "phanbientailieu",
                sql: "buocduyet IN ('GVHDKiemTra', 'GVPBPhanBien', 'KhoaXacNhan', 'GVHDDuyetGiuaKy', 'GVHDDuyetCuoiKy')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_phanbientailieu_buocduyet",
                table: "phanbientailieu");

            migrationBuilder.AddCheckConstraint(
                name: "ck_phanbientailieu_buocduyet",
                table: "phanbientailieu",
                sql: "buocduyet IN ('GVHDKiemTra', 'GVPBPhanBien', 'KhoaXacNhan', 'GVHDDuyetGiuaKy')");
        }
    }
}
