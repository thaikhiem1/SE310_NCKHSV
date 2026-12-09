using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTongHopDiem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "tonghopdiem",
                columns: table => new
                {
                    matonghop = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    lanbaove = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    diemgvhd = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    diemgvpb = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    diemhoidong = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    diemtong = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    xeploai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ketluanhd = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ketquacuoi = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    trangthai = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValue: "Nhap"),
                    manguoicongbo = table.Column<int>(type: "integer", nullable: true),
                    ngaytinh = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ngaycongbo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tonghopdiem", x => x.matonghop);
                    table.CheckConstraint("ck_tonghop_diemgvhd", "diemgvhd IS NULL OR diemgvhd BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_tonghop_diemgvpb", "diemgvpb IS NULL OR diemgvpb BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_tonghop_diemhoidong", "diemhoidong IS NULL OR diemhoidong BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_tonghop_diemtong", "diemtong IS NULL OR diemtong BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_tonghop_ketluan", "ketluanhd IS NULL OR ketluanhd IN ('Dat', 'DatCoChinhSua', 'KhongDat')");
                    table.CheckConstraint("ck_tonghop_ketquacuoi", "ketquacuoi IS NULL OR ketquacuoi IN ('Dat', 'KhongDat')");
                    table.CheckConstraint("ck_tonghop_lanbaove", "lanbaove >= 1");
                    table.CheckConstraint("ck_tonghop_trangthai", "trangthai IN ('Nhap', 'DaTinh', 'DaCongBo', 'DaDieuChinh')");
                    table.ForeignKey(
                        name: "tonghopdiem_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "tonghopdiem_manguoicongbo_fkey",
                        column: x => x.manguoicongbo,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tonghopdiem_manguoicongbo",
                table: "tonghopdiem",
                column: "manguoicongbo");

            migrationBuilder.CreateIndex(
                name: "uq_tonghop",
                table: "tonghopdiem",
                columns: new[] { "madetai", "lanbaove" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tonghopdiem");
        }
    }
}
