using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class RegistrationGuardIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_mocthoigian_madot_loaimoc",
                table: "mocthoigian",
                columns: new[] { "madot", "loaimoc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_dotdangky_one_active",
                table: "dotdangky",
                column: "trangthai",
                unique: true,
                filter: "trangthai = 'DaKichHoat' AND daxoa = false");

            migrationBuilder.CreateIndex(
                name: "IX_camdangky_masinhvien_manghiemthu",
                table: "camdangky",
                columns: new[] { "masinhvien", "manghiemthu" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_mocthoigian_madot_loaimoc",
                table: "mocthoigian");

            migrationBuilder.DropIndex(
                name: "ux_dotdangky_one_active",
                table: "dotdangky");

            migrationBuilder.DropIndex(
                name: "IX_camdangky_masinhvien_manghiemthu",
                table: "camdangky");
        }
    }
}
