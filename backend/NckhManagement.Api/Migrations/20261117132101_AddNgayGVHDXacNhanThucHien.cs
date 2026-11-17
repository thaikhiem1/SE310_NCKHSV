using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddNgayGVHDXacNhanThucHien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ngaygvhdxacnhanthuchien",
                table: "detai",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ngaygvhdxacnhanthuchien",
                table: "detai");
        }
    }
}
