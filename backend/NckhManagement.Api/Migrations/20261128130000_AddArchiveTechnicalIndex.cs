using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace NckhManagement.Api.Migrations;

public partial class AddArchiveTechnicalIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "chimucluutru",
            columns: table => new
            {
                madetai = table.Column<int>(type: "integer", nullable: false),
                linhvuc = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                tukhoa = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                ngaycapnhat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_chimucluutru", x => x.madetai);
                table.ForeignKey("chimucluutru_madetai_fkey", x => x.madetai, "detai", "madetai", onDelete: ReferentialAction.Restrict);
            });
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("chimucluutru");
}
