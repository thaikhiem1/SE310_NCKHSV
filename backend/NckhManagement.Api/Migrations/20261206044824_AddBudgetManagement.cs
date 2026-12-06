using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBudgetManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cauhinhkinhphidot",
                columns: table => new
                {
                    macauhinhkinhphi = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    hanmuctoidamoidetai = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                    tyletamungtoida = table.Column<decimal>(type: "numeric(5,2)", nullable: false, defaultValue: 50m),
                    batbuocquyettoantruocnghiemthu = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    chophepbo_sungdutoan = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ghichu = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    manguoicapnhat = table.Column<int>(type: "integer", nullable: true),
                    ngaycapnhat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cauhinhkinhphidot", x => x.macauhinhkinhphi);
                    table.CheckConstraint("ck_chkpd_hanmuc", "hanmuctoidamoidetai >= 0");
                    table.CheckConstraint("ck_chkpd_tamung", "tyletamungtoida >= 0 AND tyletamungtoida <= 100");
                    table.ForeignKey(
                        name: "FK_cauhinhkinhphidot_dotdangky_madot",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "dutoankinhphi",
                columns: table => new
                {
                    madutoan = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    phienban = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    tongdutoan = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                    hanmucduoccap = table.Column<decimal>(type: "numeric(18,0)", nullable: true),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Nhap"),
                    lydo = table.Column<string>(type: "text", nullable: true),
                    manguoitao = table.Column<int>(type: "integer", nullable: false),
                    manguoixacnhangvhd = table.Column<int>(type: "integer", nullable: true),
                    ngayxacnhangvhd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    manguoiduyetkhoa = table.Column<int>(type: "integer", nullable: true),
                    ngayduyetkhoa = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngaycapnhat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dutoankinhphi", x => x.madutoan);
                    table.CheckConstraint("ck_dutoan_hanmuc", "hanmucduoccap IS NULL OR hanmucduoccap >= 0");
                    table.CheckConstraint("ck_dutoan_phienban", "phienban >= 1");
                    table.CheckConstraint("ck_dutoan_tong", "tongdutoan > 0");
                    table.CheckConstraint("ck_dutoan_trangthai", "trangthai IN ('Nhap','ChoGVHD','ChoKhoa','DaDuyet','TuChoi','ThayThe')");
                    table.ForeignKey(
                        name: "FK_dutoankinhphi_detai_madetai",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_dutoankinhphi_nguoidung_manguoitao",
                        column: x => x.manguoitao,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hangmucdutoan",
                columns: table => new
                {
                    mahangmuc = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madutoan = table.Column<int>(type: "integer", nullable: false),
                    loaichiphi = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    tenkhoanmuc = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sotiendukien = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                    ghichu = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hangmucdutoan", x => x.mahangmuc);
                    table.CheckConstraint("ck_hangmuc_loai", "loaichiphi IN ('VatTuThietBi','DuLieuCloud','InAnKhaoSat','CongBoKhoaHoc','Khac')");
                    table.CheckConstraint("ck_hangmuc_sotien", "sotiendukien > 0");
                    table.ForeignKey(
                        name: "FK_hangmucdutoan_dutoankinhphi_madutoan",
                        column: x => x.madutoan,
                        principalTable: "dutoankinhphi",
                        principalColumn: "madutoan",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "khoanchikinhphi",
                columns: table => new
                {
                    makhoanchi = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    madutoan = table.Column<int>(type: "integer", nullable: false),
                    mahangmuc = table.Column<int>(type: "integer", nullable: true),
                    loaigiaodich = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    sotiendenghi = table.Column<decimal>(type: "numeric(18,0)", nullable: false),
                    sotienduyet = table.Column<decimal>(type: "numeric(18,0)", nullable: true),
                    noidung = table.Column<string>(type: "text", nullable: false),
                    matailieuchungtu = table.Column<int>(type: "integer", nullable: true),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChoGVHD"),
                    mathamchieugiaingan = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    lydotuchoi = table.Column<string>(type: "text", nullable: true),
                    manguoidenghi = table.Column<int>(type: "integer", nullable: false),
                    manguoixacnhangvhd = table.Column<int>(type: "integer", nullable: true),
                    ngayxacnhangvhd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    manguoiduyetkhoa = table.Column<int>(type: "integer", nullable: true),
                    ngayduyetkhoa = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    manguoigiaingan = table.Column<int>(type: "integer", nullable: true),
                    ngaygiaingan = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngaycapnhat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_khoanchikinhphi", x => x.makhoanchi);
                    table.CheckConstraint("ck_khoanchi_loai", "loaigiaodich IN ('TamUng','ThanhToan','HoanUng')");
                    table.CheckConstraint("ck_khoanchi_sotien", "sotiendenghi > 0 AND (sotienduyet IS NULL OR sotienduyet >= 0)");
                    table.CheckConstraint("ck_khoanchi_trangthai", "trangthai IN ('ChoGVHD','ChoKhoa','DaDuyet','DaGiaiNgan','TuChoi')");
                    table.ForeignKey(
                        name: "FK_khoanchikinhphi_detai_madetai",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_khoanchikinhphi_dutoankinhphi_madutoan",
                        column: x => x.madutoan,
                        principalTable: "dutoankinhphi",
                        principalColumn: "madutoan",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khoanchikinhphi_hangmucdutoan_mahangmuc",
                        column: x => x.mahangmuc,
                        principalTable: "hangmucdutoan",
                        principalColumn: "mahangmuc",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_khoanchikinhphi_nguoidung_manguoidenghi",
                        column: x => x.manguoidenghi,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khoanchikinhphi_tailieu_matailieuchungtu",
                        column: x => x.matailieuchungtu,
                        principalTable: "tailieu",
                        principalColumn: "matailieu",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cauhinhkinhphidot_madot",
                table: "cauhinhkinhphidot",
                column: "madot",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dutoankinhphi_madetai_phienban",
                table: "dutoankinhphi",
                columns: new[] { "madetai", "phienban" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dutoankinhphi_manguoitao",
                table: "dutoankinhphi",
                column: "manguoitao");

            migrationBuilder.CreateIndex(
                name: "IX_hangmucdutoan_madutoan",
                table: "hangmucdutoan",
                column: "madutoan");

            migrationBuilder.CreateIndex(
                name: "IX_khoanchikinhphi_madetai",
                table: "khoanchikinhphi",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_khoanchikinhphi_madutoan",
                table: "khoanchikinhphi",
                column: "madutoan");

            migrationBuilder.CreateIndex(
                name: "IX_khoanchikinhphi_mahangmuc",
                table: "khoanchikinhphi",
                column: "mahangmuc");

            migrationBuilder.CreateIndex(
                name: "IX_khoanchikinhphi_manguoidenghi",
                table: "khoanchikinhphi",
                column: "manguoidenghi");

            migrationBuilder.CreateIndex(
                name: "IX_khoanchikinhphi_matailieuchungtu",
                table: "khoanchikinhphi",
                column: "matailieuchungtu");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cauhinhkinhphidot");

            migrationBuilder.DropTable(
                name: "khoanchikinhphi");

            migrationBuilder.DropTable(
                name: "hangmucdutoan");

            migrationBuilder.DropTable(
                name: "dutoankinhphi");
        }
    }
}
