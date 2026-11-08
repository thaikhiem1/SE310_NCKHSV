using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddKhoaToNguoiDung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "khoa",
                table: "nguoidung",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "khoa",
                table: "nguoidung");
        }
    }
}
