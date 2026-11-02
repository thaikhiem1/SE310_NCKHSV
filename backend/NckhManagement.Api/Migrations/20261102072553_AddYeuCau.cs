using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddYeuCau : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "yeucau",
                columns: table => new
                {
                    mayeucau = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    loaiyeucau = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    madot = table.Column<int>(type: "integer", nullable: true),
                    madetai = table.Column<int>(type: "integer", nullable: true),
                    malichbaove = table.Column<int>(type: "integer", nullable: true),
                    manguoigui = table.Column<int>(type: "integer", nullable: false),
                    lydo = table.Column<string>(type: "text", nullable: false),
                    noidungdexuat = table.Column<string>(type: "jsonb", nullable: true),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChoDuyet"),
                    manguoiduyet = table.Column<int>(type: "integer", nullable: true),
                    ngaygui = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngayduyet = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    hanmoi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ghichuduyet = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_yeucau", x => x.mayeucau);
                    table.CheckConstraint("ck_yeucau_trangthai", "trangthai IN ('ChoDuyet', 'DaDuyet', 'TuChoi', 'DaHuy')");
                    table.ForeignKey(
                        name: "fk_yeucau_detai",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_yeucau_dotdangky",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_yeucau_lichbaove",
                        column: x => x.malichbaove,
                        principalTable: "lichbaove",
                        principalColumn: "malich",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_yeucau_nguoiduyet",
                        column: x => x.manguoiduyet,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_yeucau_nguoigui",
                        column: x => x.manguoigui,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_yeucau_madetai",
                table: "yeucau",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_yeucau_madot",
                table: "yeucau",
                column: "madot");

            migrationBuilder.CreateIndex(
                name: "IX_yeucau_malichbaove",
                table: "yeucau",
                column: "malichbaove");

            migrationBuilder.CreateIndex(
                name: "IX_yeucau_manguoiduyet",
                table: "yeucau",
                column: "manguoiduyet");

            migrationBuilder.CreateIndex(
                name: "IX_yeucau_manguoigui",
                table: "yeucau",
                column: "manguoigui");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "yeucau");
        }
    }
}
