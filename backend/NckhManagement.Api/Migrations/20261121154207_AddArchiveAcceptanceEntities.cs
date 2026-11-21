using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddArchiveAcceptanceEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "chungnhan",
                columns: table => new
                {
                    machungnhan = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    sohieu = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    manghiemthu = table.Column<int>(type: "integer", nullable: false),
                    matailieu = table.Column<int>(type: "integer", nullable: true),
                    ngaycap = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    manguoicap = table.Column<int>(type: "integer", nullable: false),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "DaCap")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chungnhan", x => x.machungnhan);
                    table.CheckConstraint("ck_chungnhan_trangthai", "trangthai IN ('DaCap','ThuHoi','CapLai')");
                    table.ForeignKey(
                        name: "chungnhan_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chungnhan_manghiemthu_fkey",
                        column: x => x.manghiemthu,
                        principalTable: "nghiemthu",
                        principalColumn: "manghiemthu",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chungnhan_manguoicap_fkey",
                        column: x => x.manguoicap,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chungnhan_matailieu_fkey",
                        column: x => x.matailieu,
                        principalTable: "tailieu",
                        principalColumn: "matailieu",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hosoluutru",
                columns: table => new
                {
                    mahoso = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    lannop = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    trangthai = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false, defaultValue: "ChoNop"),
                    hannop = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    solangiahan = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    hannopmoi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    manguoixacnhangvhd = table.Column<int>(type: "integer", nullable: true),
                    ngayxacnhangvhd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    manguoikiemtrakhoa = table.Column<int>(type: "integer", nullable: true),
                    ngaykiemtrakhoa = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tomtatketqua = table.Column<string>(type: "text", nullable: true),
                    ghichu = table.Column<string>(type: "text", nullable: true),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hosoluutru", x => x.mahoso);
                    table.CheckConstraint("ck_hoso_lannop", "lannop >= 1");
                    table.CheckConstraint("ck_hoso_solangiahan", "solangiahan >= 0");
                    table.CheckConstraint("ck_hoso_trangthai", "trangthai IN ('ChoNop','DaNop','CanBoSung','DaXacNhanGVHD','DaKiemTra','QuaHan','HoanTat')");
                    table.ForeignKey(
                        name: "hosoluutru_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "hosoluutru_manguoikiemtrakhoa_fkey",
                        column: x => x.manguoikiemtrakhoa,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "hosoluutru_manguoixacnhangvhd_fkey",
                        column: x => x.manguoixacnhangvhd,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sanphamdaura",
                columns: table => new
                {
                    masanpham = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    tensanpham = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    loaisanpham = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    mota = table.Column<string>(type: "text", nullable: true),
                    matailieu = table.Column<int>(type: "integer", nullable: true),
                    ngaykhaibao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sanphamdaura", x => x.masanpham);
                    table.ForeignKey(
                        name: "sanphamdaura_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "sanphamdaura_matailieu_fkey",
                        column: x => x.matailieu,
                        principalTable: "tailieu",
                        principalColumn: "matailieu",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "chitiethosoluutru",
                columns: table => new
                {
                    mahoso = table.Column<int>(type: "integer", nullable: false),
                    matailieu = table.Column<int>(type: "integer", nullable: false),
                    loaihoso = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    batbuoc = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    trangthaikiemtra = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChoKiemTra"),
                    ghichu = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chitiethosoluutru", x => new { x.mahoso, x.matailieu });
                    table.ForeignKey(
                        name: "chitiethoso_mahoso_fkey",
                        column: x => x.mahoso,
                        principalTable: "hosoluutru",
                        principalColumn: "mahoso",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chitiethoso_matailieu_fkey",
                        column: x => x.matailieu,
                        principalTable: "tailieu",
                        principalColumn: "matailieu",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_chitiethosoluutru_matailieu",
                table: "chitiethosoluutru",
                column: "matailieu");

            migrationBuilder.CreateIndex(
                name: "IX_chungnhan_manghiemthu",
                table: "chungnhan",
                column: "manghiemthu");

            migrationBuilder.CreateIndex(
                name: "IX_chungnhan_manguoicap",
                table: "chungnhan",
                column: "manguoicap");

            migrationBuilder.CreateIndex(
                name: "IX_chungnhan_matailieu",
                table: "chungnhan",
                column: "matailieu");

            migrationBuilder.CreateIndex(
                name: "IX_chungnhan_sohieu",
                table: "chungnhan",
                column: "sohieu",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_chungnhan_hieuluc",
                table: "chungnhan",
                column: "madetai",
                unique: true,
                filter: "trangthai IN ('DaCap', 'CapLai')");

            migrationBuilder.CreateIndex(
                name: "IX_hosoluutru_manguoikiemtrakhoa",
                table: "hosoluutru",
                column: "manguoikiemtrakhoa");

            migrationBuilder.CreateIndex(
                name: "IX_hosoluutru_manguoixacnhangvhd",
                table: "hosoluutru",
                column: "manguoixacnhangvhd");

            migrationBuilder.CreateIndex(
                name: "uq_hoso_lannop",
                table: "hosoluutru",
                columns: new[] { "madetai", "lannop" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sanphamdaura_madetai",
                table: "sanphamdaura",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_sanphamdaura_matailieu",
                table: "sanphamdaura",
                column: "matailieu");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chitiethosoluutru");

            migrationBuilder.DropTable(
                name: "chungnhan");

            migrationBuilder.DropTable(
                name: "sanphamdaura");

            migrationBuilder.DropTable(
                name: "hosoluutru");
        }
    }
}
