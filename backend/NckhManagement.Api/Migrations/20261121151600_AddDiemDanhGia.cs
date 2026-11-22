using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDiemDanhGia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "diemdanhgia",
                columns: table => new
                {
                    madiem = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    manguoicham = table.Column<int>(type: "integer", nullable: false),
                    malich = table.Column<int>(type: "integer", nullable: true),
                    loaidiem = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    diemso = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    diemliet = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    lydodiemliet = table.Column<string>(type: "text", nullable: true),
                    nhanxet = table.Column<string>(type: "text", nullable: true),
                    thoigiannhap = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    thoigianchot = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_diemdanhgia", x => x.madiem);
                    table.CheckConstraint("ck_diem_diemso", "diemso BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_diem_liet", "diemliet = FALSE OR lydodiemliet IS NOT NULL");
                    table.CheckConstraint("ck_diem_loai", "loaidiem IN ('DiemGVHD', 'DiemGVPB', 'DiemHoiDong')");
                    table.CheckConstraint("ck_diem_malich", "(loaidiem = 'DiemHoiDong' AND malich IS NOT NULL) OR (loaidiem <> 'DiemHoiDong' AND malich IS NULL)");
                    table.ForeignKey(
                        name: "diemdanhgia_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "diemdanhgia_malich_fkey",
                        column: x => x.malich,
                        principalTable: "lichbaove",
                        principalColumn: "malich",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "diemdanhgia_manguoicham_fkey",
                        column: x => x.manguoicham,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_diemdanhgia_manguoicham",
                table: "diemdanhgia",
                column: "manguoicham");

            migrationBuilder.CreateIndex(
                name: "ux_diem_gv_mot_lan",
                table: "diemdanhgia",
                columns: new[] { "madetai", "loaidiem" },
                unique: true,
                filter: "loaidiem IN ('DiemGVHD', 'DiemGVPB')");

            migrationBuilder.CreateIndex(
                name: "ux_diem_hd_moi_nguoi",
                table: "diemdanhgia",
                columns: new[] { "malich", "manguoicham" },
                unique: true,
                filter: "loaidiem = 'DiemHoiDong'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "diemdanhgia");
        }
    }
}
