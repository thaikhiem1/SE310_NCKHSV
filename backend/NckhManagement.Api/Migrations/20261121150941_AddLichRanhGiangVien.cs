using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLichRanhGiangVien : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "lichranhgiangvien",
                columns: table => new
                {
                    malichranh = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    magiangvien = table.Column<int>(type: "integer", nullable: false),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    batdau = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ketthuc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ghichu = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lichranhgiangvien", x => x.malichranh);
                    table.CheckConstraint("ck_lichranh_thoigian", "ketthuc > batdau");
                    table.ForeignKey(
                        name: "lichranhgiangvien_madot_fkey",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "lichranhgiangvien_magiangvien_fkey",
                        column: x => x.magiangvien,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_lichranh_gv_dot",
                table: "lichranhgiangvien",
                columns: new[] { "magiangvien", "madot" });

            migrationBuilder.CreateIndex(
                name: "IX_lichranhgiangvien_madot",
                table: "lichranhgiangvien",
                column: "madot");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "lichranhgiangvien");
        }
    }
}
