using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPhucKhao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "phuckhao",
                columns: table => new
                {
                    maphuckhao = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    madiem = table.Column<int>(type: "integer", nullable: true),
                    matonghop = table.Column<int>(type: "integer", nullable: true),
                    manguoigui = table.Column<int>(type: "integer", nullable: false),
                    lydo = table.Column<string>(type: "text", nullable: false),
                    minhchung = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChoXuLy"),
                    manguoiduocchuyen = table.Column<int>(type: "integer", nullable: true),
                    phanhoi = table.Column<string>(type: "text", nullable: true),
                    ketqua = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    manguoixuly = table.Column<int>(type: "integer", nullable: true),
                    ngaygui = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngayxuly = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    diemcu = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    diemmoi = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phuckhao", x => x.maphuckhao);
                    table.CheckConstraint("ck_phuckhao_diemmoi", "ketqua IS DISTINCT FROM 'DieuChinh' OR diemmoi IS NOT NULL");
                    table.CheckConstraint("ck_phuckhao_doi_tuong", "madiem IS NOT NULL OR matonghop IS NOT NULL");
                    table.CheckConstraint("ck_phuckhao_ketqua", "ketqua IS NULL OR ketqua IN ('GiuNguyen', 'DieuChinh')");
                    table.ForeignKey(
                        name: "phuckhao_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "phuckhao_madiem_fkey",
                        column: x => x.madiem,
                        principalTable: "diemdanhgia",
                        principalColumn: "madiem",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "phuckhao_manguoiduocchuyen_fkey",
                        column: x => x.manguoiduocchuyen,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "phuckhao_manguoigui_fkey",
                        column: x => x.manguoigui,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "phuckhao_manguoixuly_fkey",
                        column: x => x.manguoixuly,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "phuckhao_matonghop_fkey",
                        column: x => x.matonghop,
                        principalTable: "tonghopdiem",
                        principalColumn: "matonghop",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_phuckhao_madetai",
                table: "phuckhao",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_phuckhao_madiem",
                table: "phuckhao",
                column: "madiem");

            migrationBuilder.CreateIndex(
                name: "IX_phuckhao_manguoiduocchuyen",
                table: "phuckhao",
                column: "manguoiduocchuyen");

            migrationBuilder.CreateIndex(
                name: "IX_phuckhao_manguoigui",
                table: "phuckhao",
                column: "manguoigui");

            migrationBuilder.CreateIndex(
                name: "IX_phuckhao_manguoixuly",
                table: "phuckhao",
                column: "manguoixuly");

            migrationBuilder.CreateIndex(
                name: "IX_phuckhao_matonghop",
                table: "phuckhao",
                column: "matonghop");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "phuckhao");
        }
    }
}
