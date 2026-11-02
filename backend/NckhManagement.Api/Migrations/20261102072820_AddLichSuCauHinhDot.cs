using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLichSuCauHinhDot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lichsucauhinhdot",
                columns: table => new
                {
                    malichsu = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    mayeucau = table.Column<int>(type: "integer", nullable: true),
                    manguoithaydoi = table.Column<int>(type: "integer", nullable: false),
                    phienban = table.Column<int>(type: "integer", nullable: false),
                    giatricu = table.Column<string>(type: "jsonb", nullable: false),
                    giatrimoi = table.Column<string>(type: "jsonb", nullable: false),
                    lydo = table.Column<string>(type: "text", nullable: false),
                    ngaythaydoi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lichsucauhinhdot", x => x.malichsu);
                    table.ForeignKey(
                        name: "fk_lichsucauhinhdot_dotdangky",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lichsucauhinhdot_nguoidung",
                        column: x => x.manguoithaydoi,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lichsucauhinhdot_yeucau",
                        column: x => x.mayeucau,
                        principalTable: "yeucau",
                        principalColumn: "mayeucau",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_lichsucauhinhdot_manguoithaydoi",
                table: "lichsucauhinhdot",
                column: "manguoithaydoi");

            migrationBuilder.CreateIndex(
                name: "IX_lichsucauhinhdot_mayeucau",
                table: "lichsucauhinhdot",
                column: "mayeucau");

            migrationBuilder.CreateIndex(
                name: "uq_lichsucauhinh",
                table: "lichsucauhinhdot",
                columns: new[] { "madot", "phienban" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lichsucauhinhdot");
        }
    }
}
