using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddOutlineSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_tailieu_madetai",
                table: "tailieu");

            migrationBuilder.CreateIndex(
                name: "uq_vaitrogiangvien_gvpb_hieuluc",
                table: "vaitrogiangvien",
                column: "madetai",
                unique: true,
                filter: "loaivaitro = 'GVPB' AND ngayketthuc IS NULL");

            migrationBuilder.CreateIndex(
                name: "uq_tailieu_detai_loai_phienban",
                table: "tailieu",
                columns: new[] { "madetai", "loaitailieu", "phienban" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "uq_vaitrogiangvien_gvpb_hieuluc",
                table: "vaitrogiangvien");

            migrationBuilder.DropIndex(
                name: "uq_tailieu_detai_loai_phienban",
                table: "tailieu");

            migrationBuilder.CreateIndex(
                name: "IX_tailieu_madetai",
                table: "tailieu",
                column: "madetai");
        }
    }
}
