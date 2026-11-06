using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPhienDangNhap : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "phiendangnhap",
                columns: table => new
                {
                    maphien = table.Column<Guid>(type: "uuid", nullable: false),
                    manguoidung = table.Column<int>(type: "integer", nullable: false),
                    thoigiantao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    thoigianhethan = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    thoigianthuhoi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    diachiip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    useragent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phiendangnhap", x => x.maphien);
                    table.ForeignKey(
                        name: "phiendangnhap_manguoidung_fkey",
                        column: x => x.manguoidung,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_phiendangnhap_manguoidung",
                table: "phiendangnhap",
                column: "manguoidung");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "phiendangnhap");
        }
    }
}
