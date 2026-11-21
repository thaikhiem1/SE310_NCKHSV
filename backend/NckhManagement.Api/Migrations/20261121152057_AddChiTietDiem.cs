using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddChiTietDiem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "chitietdiem",
                columns: table => new
                {
                    madiem = table.Column<int>(type: "integer", nullable: false),
                    matieuchi = table.Column<int>(type: "integer", nullable: false),
                    diem = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    nhanxet = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chitietdiem", x => new { x.madiem, x.matieuchi });
                    table.CheckConstraint("ck_chitietdiem_diem", "diem BETWEEN 0 AND 10");
                    table.ForeignKey(
                        name: "chitietdiem_madiem_fkey",
                        column: x => x.madiem,
                        principalTable: "diemdanhgia",
                        principalColumn: "madiem",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chitietdiem_matieuchi_fkey",
                        column: x => x.matieuchi,
                        principalTable: "tieuchirubric",
                        principalColumn: "matieuchi",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_chitietdiem_matieuchi",
                table: "chitietdiem",
                column: "matieuchi");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chitietdiem");
        }
    }
}
