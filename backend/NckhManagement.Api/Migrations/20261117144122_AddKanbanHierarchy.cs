using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddKanbanHierarchy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "daxoa",
                table: "giaidoan",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "magiaidoancha",
                table: "giaidoan",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ngayxoa",
                table: "giaidoan",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "trangthai",
                table: "giaidoan",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "ChuaBatDau");

            // Milestone cũ (nếu có) dùng trạng thái Mo; sprint giữ mặc định ChuaBatDau. Phải chạy trước ràng buộc kiểm tra.
            migrationBuilder.Sql("UPDATE giaidoan SET trangthai = 'Mo' WHERE loaigiaidoan = 'Milestone';");

            migrationBuilder.CreateIndex(
                name: "ix_giaidoan_magiaidoancha",
                table: "giaidoan",
                column: "magiaidoancha");

            migrationBuilder.CreateIndex(
                name: "uq_giaidoan_sprint_dangchay",
                table: "giaidoan",
                column: "madetai",
                unique: true,
                filter: "trangthai = 'DangChay' AND daxoa = FALSE");

            migrationBuilder.AddCheckConstraint(
                name: "ck_giaidoan_cha",
                table: "giaidoan",
                sql: "magiaidoancha IS NULL OR (loaigiaidoan = 'Sprint' AND magiaidoancha <> magiaidoan)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_giaidoan_trangthai",
                table: "giaidoan",
                sql: "(loaigiaidoan = 'Sprint' AND trangthai IN ('ChuaBatDau', 'DangChay', 'DaKetThuc')) OR (loaigiaidoan = 'Milestone' AND trangthai IN ('Mo', 'DaChot'))");

            migrationBuilder.AddForeignKey(
                name: "giaidoan_magiaidoancha_fkey",
                table: "giaidoan",
                column: "magiaidoancha",
                principalTable: "giaidoan",
                principalColumn: "magiaidoan",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "giaidoan_magiaidoancha_fkey",
                table: "giaidoan");

            migrationBuilder.DropIndex(
                name: "ix_giaidoan_magiaidoancha",
                table: "giaidoan");

            migrationBuilder.DropIndex(
                name: "uq_giaidoan_sprint_dangchay",
                table: "giaidoan");

            migrationBuilder.DropCheckConstraint(
                name: "ck_giaidoan_cha",
                table: "giaidoan");

            migrationBuilder.DropCheckConstraint(
                name: "ck_giaidoan_trangthai",
                table: "giaidoan");

            migrationBuilder.DropColumn(
                name: "daxoa",
                table: "giaidoan");

            migrationBuilder.DropColumn(
                name: "magiaidoancha",
                table: "giaidoan");

            migrationBuilder.DropColumn(
                name: "ngayxoa",
                table: "giaidoan");

            migrationBuilder.DropColumn(
                name: "trangthai",
                table: "giaidoan");
        }
    }
}
