using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCouncilSchedulingRoomsAndVersioning : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_nhatkyhethong_hanhdong",
                table: "nhatkyhethong");

            migrationBuilder.AddColumn<short>(
                name: "solanthu",
                table: "thongbao",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AlterColumn<string>(
                name: "phongbaove",
                table: "lichbaove",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<int>(
                name: "maphong",
                table: "lichbaove",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "phienban",
                table: "lichbaove",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "phongbaove",
                columns: table => new
                {
                    maphong = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenphong = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    succhua = table.Column<int>(type: "integer", nullable: true),
                    hoatdong = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ghichu = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phongbaove", x => x.maphong);
                    table.CheckConstraint("ck_phongbaove_succhua", "succhua IS NULL OR succhua > 0");
                });

            migrationBuilder.CreateTable(
                name: "khungphongbaove",
                columns: table => new
                {
                    makhung = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    maphong = table.Column<int>(type: "integer", nullable: false),
                    batdau = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ketthuc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_khungphongbaove", x => x.makhung);
                    table.CheckConstraint("ck_khungphongbaove_thoigian", "ketthuc > batdau");
                    table.ForeignKey(
                        name: "khungphongbaove_madot_fkey",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "khungphongbaove_maphong_fkey",
                        column: x => x.maphong,
                        principalTable: "phongbaove",
                        principalColumn: "maphong",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_nhatkyhethong_hanhdong",
                table: "nhatkyhethong",
                sql: "hanhdong IN ('LOGIN', 'LOGOUT', 'VIEW', 'ADD', 'UPDATE', 'CANCEL', 'LOCK', 'UNLOCK', 'AUTO_LOCK', 'DELETE', 'EXPORT', 'APPROVE', 'REJECT', 'XepLich.XemTruoc', 'XepLich.ChinhTay', 'XepLich.DuyetLich', 'XepLich.DoiLich')");

            migrationBuilder.CreateIndex(
                name: "ix_lichbaove_phong_batdau",
                table: "lichbaove",
                columns: new[] { "maphong", "thoigianbatdau" });

            migrationBuilder.CreateIndex(
                name: "ix_khungphong_dot_batdau",
                table: "khungphongbaove",
                columns: new[] { "madot", "batdau" });

            migrationBuilder.CreateIndex(
                name: "IX_khungphongbaove_maphong",
                table: "khungphongbaove",
                column: "maphong");

            migrationBuilder.CreateIndex(
                name: "uq_khungphong_dot_phong_batdau",
                table: "khungphongbaove",
                columns: new[] { "madot", "maphong", "batdau" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_phongbaove_tenphong",
                table: "phongbaove",
                column: "tenphong",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "lichbaove_maphong_fkey",
                table: "lichbaove",
                column: "maphong",
                principalTable: "phongbaove",
                principalColumn: "maphong",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "lichbaove_maphong_fkey",
                table: "lichbaove");

            migrationBuilder.DropTable(
                name: "khungphongbaove");

            migrationBuilder.DropTable(
                name: "phongbaove");

            migrationBuilder.DropCheckConstraint(
                name: "ck_nhatkyhethong_hanhdong",
                table: "nhatkyhethong");

            migrationBuilder.DropIndex(
                name: "ix_lichbaove_phong_batdau",
                table: "lichbaove");

            migrationBuilder.DropColumn(
                name: "solanthu",
                table: "thongbao");

            migrationBuilder.DropColumn(
                name: "maphong",
                table: "lichbaove");

            migrationBuilder.DropColumn(
                name: "phienban",
                table: "lichbaove");

            migrationBuilder.AlterColumn<string>(
                name: "phongbaove",
                table: "lichbaove",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AddCheckConstraint(
                name: "ck_nhatkyhethong_hanhdong",
                table: "nhatkyhethong",
                sql: "hanhdong IN ('LOGIN', 'LOGOUT', 'VIEW', 'ADD', 'UPDATE', 'CANCEL', 'LOCK', 'UNLOCK', 'AUTO_LOCK', 'DELETE', 'EXPORT', 'APPROVE', 'REJECT')");
        }
    }
}
