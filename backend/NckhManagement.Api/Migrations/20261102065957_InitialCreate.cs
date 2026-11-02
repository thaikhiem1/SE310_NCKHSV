using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "nguoidung",
                columns: table => new
                {
                    manguoidung = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    maso = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    hoten = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    vairohethong = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    dakhoa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    daxoa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngaycapnhat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nguoidung", x => x.manguoidung);
                    table.CheckConstraint("ck_nguoidung_vairohethong", "vairohethong IN ('SinhVien', 'GiangVien', 'Khoa', 'Admin')");
                });

            migrationBuilder.CreateTable(
                name: "dotdangky",
                columns: table => new
                {
                    madot = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    tendot = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ngaybatdau = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ngayketthuc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    dakhoacauhinh = table.Column<bool>(type: "boolean", nullable: false),
                    manguoitao = table.Column<int>(type: "integer", nullable: false),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ngaykichhoat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    thutukichhoat = table.Column<int>(type: "integer", nullable: true),
                    daxoa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    dulieuwizardnhap = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dotdangky", x => x.madot);
                    table.CheckConstraint("ck_dotdangky_trangthai", "trangthai IN ('Nhap', 'DaKichHoat', 'KetThuc')");
                    table.ForeignKey(
                        name: "fk_dotdangky_nguoidung_manguoitao",
                        column: x => x.manguoitao,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mauthongbao",
                columns: table => new
                {
                    mamau = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    loaithongbao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kenhgui = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tieudemau = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    noidungmau = table.Column<string>(type: "text", nullable: false),
                    bat = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    manguoicapnhat = table.Column<int>(type: "integer", nullable: true),
                    ngaycapnhat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mauthongbao", x => x.mamau);
                    table.CheckConstraint("ck_mauthongbao_kenhgui", "kenhgui IN ('TrongHeThong', 'Email', 'ZaloZNS')");
                    table.ForeignKey(
                        name: "mauthongbao_manguoicapnhat_fkey",
                        column: x => x.manguoicapnhat,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cauhinhdot",
                columns: table => new
                {
                    macauhinh = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    sotvtoithieu = table.Column<int>(type: "integer", nullable: false),
                    sotvtoida = table.Column<int>(type: "integer", nullable: false),
                    dieukientinchi = table.Column<int>(type: "integer", nullable: false),
                    sodetaitoidagvhd = table.Column<int>(type: "integer", nullable: false),
                    nguongtrunglapcanhbao = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    nguongtrunglapchan = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    solannoplaibaocao = table.Column<int>(type: "integer", nullable: false),
                    sovongsuadecuong = table.Column<int>(type: "integer", nullable: false),
                    sotvhoidongtoithieu = table.Column<int>(type: "integer", nullable: false),
                    nguongchenhlechdiem = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    solanbaovelaitoida = table.Column<int>(type: "integer", nullable: false),
                    solangiahanhoso = table.Column<int>(type: "integer", nullable: false),
                    sodotcamdangky = table.Column<int>(type: "integer", nullable: false),
                    batbaocaogiuaky = table.Column<bool>(type: "boolean", nullable: false),
                    chophepboquabuockanban = table.Column<bool>(type: "boolean", nullable: false),
                    trongsogvhd = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    trongsogvpb = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    trongsohoidong = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    diemdat = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    thangxeploai = table.Column<string>(type: "jsonb", nullable: false),
                    danhmuchosobatbuoc = table.Column<string>(type: "jsonb", nullable: false),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cauhinhdot", x => x.macauhinh);
                    table.ForeignKey(
                        name: "fk_cauhinhdot_dotdangky",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "detai",
                columns: table => new
                {
                    madetai = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    tendetai = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    mota = table.Column<string>(type: "text", nullable: true),
                    muctieu = table.Column<string>(type: "text", nullable: true),
                    nguondexuat = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    manguoitao = table.Column<int>(type: "integer", nullable: false),
                    trangthai = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, defaultValue: "ChoGVHDXacNhan"),
                    khoanhomvagvhd = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    khoatendetai = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ngaycndtxacnhan = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ngaygvhdxacnhan = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    diemtong = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    xeploai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ngaycongbo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    daluutru = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ngayluutru = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngaycapnhat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_detai", x => x.madetai);
                    table.CheckConstraint("ck_detai_diemtong", "diemtong BETWEEN 0 AND 10");
                    table.CheckConstraint("ck_detai_luutru", "daluutru = FALSE OR ngayluutru IS NOT NULL");
                    table.CheckConstraint("ck_detai_nguondexuat", "nguondexuat IN ('GV_DeXuat', 'SV_DeXuat')");
                    table.ForeignKey(
                        name: "detai_madot_fkey",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "detai_manguoitao_fkey",
                        column: x => x.manguoitao,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hoidong",
                columns: table => new
                {
                    mahoidong = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    tenhoidong = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Nhap"),
                    manguoitao = table.Column<int>(type: "integer", nullable: false),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_hoidong", x => x.mahoidong);
                    table.ForeignKey(
                        name: "hoidong_madot_fkey",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "hoidong_manguoitao_fkey",
                        column: x => x.manguoitao,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mocthoigian",
                columns: table => new
                {
                    mamoc = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    loaimoc = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    tenmoc = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    hanchot = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    batbuoc = table.Column<bool>(type: "boolean", nullable: false),
                    thoigianbatdau = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_mocthoigian", x => x.mamoc);
                    table.ForeignKey(
                        name: "fk_mocthoigian_dotdangky",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tieuchirubric",
                columns: table => new
                {
                    matieuchi = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    tentieuchi = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    trongso = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    nguongdiemliet = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    thutu = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tieuchirubric", x => x.matieuchi);
                    table.ForeignKey(
                        name: "fk_tieuchirubric_dotdangky",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "giaidoan",
                columns: table => new
                {
                    magiaidoan = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    tengiaidoan = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    loaigiaidoan = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValue: "Sprint"),
                    ngaybatdau = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ngayketthuc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    manguoitao = table.Column<int>(type: "integer", nullable: false),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_giaidoan", x => x.magiaidoan);
                    table.CheckConstraint("ck_giaidoan_loaigiaidoan", "loaigiaidoan IN ('Sprint', 'Milestone')");
                    table.CheckConstraint("ck_giaidoan_thoigian", "ngayketthuc > ngaybatdau");
                    table.ForeignKey(
                        name: "giaidoan_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "giaidoan_manguoitao_fkey",
                        column: x => x.manguoitao,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "nhatkyhethong",
                columns: table => new
                {
                    manhatky = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    manguoidung = table.Column<int>(type: "integer", nullable: true),
                    madetai = table.Column<int>(type: "integer", nullable: true),
                    hanhdong = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    loaithucthe = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    mathucthe = table.Column<long>(type: "bigint", nullable: true),
                    giatricu = table.Column<string>(type: "jsonb", nullable: true),
                    giatrimoi = table.Column<string>(type: "jsonb", nullable: true),
                    lydo = table.Column<string>(type: "text", nullable: true),
                    diachiip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    thoigian = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nhatkyhethong", x => x.manhatky);
                    table.ForeignKey(
                        name: "nhatkyhethong_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "nhatkyhethong_manguoidung_fkey",
                        column: x => x.manguoidung,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "nhomsinhvien",
                columns: table => new
                {
                    manhom = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    madetai = table.Column<int>(type: "integer", nullable: true),
                    matruongnhom = table.Column<int>(type: "integer", nullable: false),
                    daxoa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nhomsinhvien", x => x.manhom);
                    table.UniqueConstraint("uq_nhom_dot", x => new { x.manhom, x.madot });
                    table.ForeignKey(
                        name: "nhomsinhvien_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "nhomsinhvien_madot_fkey",
                        column: x => x.madot,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "nhomsinhvien_matruongnhom_fkey",
                        column: x => x.matruongnhom,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "phienbandetai",
                columns: table => new
                {
                    maphienban = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    sophienban = table.Column<int>(type: "integer", nullable: false),
                    tendetai = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    mota = table.Column<string>(type: "text", nullable: true),
                    muctieu = table.Column<string>(type: "text", nullable: true),
                    manguoisua = table.Column<int>(type: "integer", nullable: false),
                    lydosua = table.Column<string>(type: "text", nullable: true),
                    ngaysua = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    tyletrunglapcaonhat = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    giaitrinhtrunglap = table.Column<string>(type: "text", nullable: true),
                    lydogvchapnhan = table.Column<string>(type: "text", nullable: true),
                    chitiettrunglap = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phienbandetai", x => x.maphienban);
                    table.CheckConstraint("ck_phienbandetai_sophienban", "sophienban >= 1");
                    table.ForeignKey(
                        name: "phienbandetai_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "phienbandetai_manguoisua_fkey",
                        column: x => x.manguoisua,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tailieu",
                columns: table => new
                {
                    matailieu = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    manguoinop = table.Column<int>(type: "integer", nullable: false),
                    loaitailieu = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kieunguon = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    duongdan = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    phienban = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    trangthai = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    quahan = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    snapshot = table.Column<string>(type: "jsonb", nullable: true),
                    ghichu = table.Column<string>(type: "text", nullable: true),
                    ngaynop = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    matailieuthaythe = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tailieu", x => x.matailieu);
                    table.CheckConstraint("ck_tailieu_kieunguon", "kieunguon IN ('Tep', 'LienKet')");
                    table.CheckConstraint("ck_tailieu_phienban", "phienban >= 1");
                    table.ForeignKey(
                        name: "tailieu_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "tailieu_manguoinop_fkey",
                        column: x => x.manguoinop,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "tailieu_matailieuthaythe_fkey",
                        column: x => x.matailieuthaythe,
                        principalTable: "tailieu",
                        principalColumn: "matailieu",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "vaitrogiangvien",
                columns: table => new
                {
                    mavaitro = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    magiangvien = table.Column<int>(type: "integer", nullable: false),
                    loaivaitro = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    giaidoanphancong = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    manguoiphancong = table.Column<int>(type: "integer", nullable: false),
                    ngayphancong = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngayketthuc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lydothaydoi = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vaitrogiangvien", x => x.mavaitro);
                    table.CheckConstraint("ck_vaitro_giaidoan", "(loaivaitro = 'GVHD' AND giaidoanphancong = 'HuongDan') OR (loaivaitro = 'GVPB' AND giaidoanphancong IN ('PhanBienDeCuong', 'ChamBaoCao'))");
                    table.CheckConstraint("ck_vaitrogiangvien_giaidoan", "giaidoanphancong IN ('HuongDan', 'PhanBienDeCuong', 'ChamBaoCao')");
                    table.CheckConstraint("ck_vaitrogiangvien_loai", "loaivaitro IN ('GVHD', 'GVPB')");
                    table.ForeignKey(
                        name: "vaitrogiangvien_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "vaitrogiangvien_magiangvien_fkey",
                        column: x => x.magiangvien,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "vaitrogiangvien_manguoiphancong_fkey",
                        column: x => x.manguoiphancong,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lichbaove",
                columns: table => new
                {
                    malich = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    mahoidong = table.Column<int>(type: "integer", nullable: false),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    lanbaove = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    phongbaove = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    thoigianbatdau = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    thoigianketthuc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "DuKien"),
                    ketluan = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    noidungcanchinhsua = table.Column<string>(type: "text", nullable: true),
                    hanchinhsua = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    manguoixacnhanchinhsua = table.Column<int>(type: "integer", nullable: true),
                    ngayxacnhanchinhsua = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    manguoichotdiem = table.Column<int>(type: "integer", nullable: true),
                    ngaychotdiem = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lichbaove", x => x.malich);
                    table.CheckConstraint("ck_lichbaove_ketluan", "ketluan IN ('Dat', 'DatCoChinhSua', 'KhongDat')");
                    table.CheckConstraint("ck_lichbaove_lanbaove", "lanbaove >= 1");
                    table.ForeignKey(
                        name: "lichbaove_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "lichbaove_mahoidong_fkey",
                        column: x => x.mahoidong,
                        principalTable: "hoidong",
                        principalColumn: "mahoidong",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "lichbaove_manguoichotdiem_fkey",
                        column: x => x.manguoichotdiem,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "lichbaove_manguoixacnhanchinhsua_fkey",
                        column: x => x.manguoixacnhanchinhsua,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "thanhvienhoidong",
                columns: table => new
                {
                    mahoidong = table.Column<int>(type: "integer", nullable: false),
                    magiangvien = table.Column<int>(type: "integer", nullable: false),
                    loaivaitro = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_thanhvienhoidong", x => new { x.mahoidong, x.magiangvien });
                    table.CheckConstraint("ck_thanhvienhoidong_loaivaitro", "loaivaitro IN ('ChuTich', 'ThuKy', 'UyVien')");
                    table.ForeignKey(
                        name: "thanhvienhoidong_magiangvien_fkey",
                        column: x => x.magiangvien,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "thanhvienhoidong_mahoidong_fkey",
                        column: x => x.mahoidong,
                        principalTable: "hoidong",
                        principalColumn: "mahoidong",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "thongbao",
                columns: table => new
                {
                    mathongbao = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    manguoidung = table.Column<int>(type: "integer", nullable: false),
                    loaithongbao = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    kenhgui = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tieude = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    noidung = table.Column<string>(type: "text", nullable: false),
                    loaidoituong = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    madoituong = table.Column<long>(type: "bigint", nullable: true),
                    mamoc = table.Column<int>(type: "integer", nullable: true),
                    songaytruochan = table.Column<int>(type: "integer", nullable: true),
                    ngaynhac = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    trangthaigui = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ChoGui"),
                    dadoc = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ngaygui = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_thongbao", x => x.mathongbao);
                    table.CheckConstraint("ck_thongbao_kenhgui", "kenhgui IN ('TrongHeThong', 'Email', 'ZaloZNS')");
                    table.CheckConstraint("ck_thongbao_trangthaigui", "trangthaigui IN ('ChoGui', 'DaGui', 'Loi')");
                    table.ForeignKey(
                        name: "thongbao_mamoc_fkey",
                        column: x => x.mamoc,
                        principalTable: "mocthoigian",
                        principalColumn: "mamoc",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "thongbao_manguoidung_fkey",
                        column: x => x.manguoidung,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "congviec",
                columns: table => new
                {
                    macongviec = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    magiaidoan = table.Column<int>(type: "integer", nullable: false),
                    manguoinhan = table.Column<int>(type: "integer", nullable: true),
                    tieude = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    mota = table.Column<string>(type: "text", nullable: true),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "CanLam"),
                    hanchot = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    daxoa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    manguoitao = table.Column<int>(type: "integer", nullable: false),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngaycapnhat = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_congviec", x => x.macongviec);
                    table.CheckConstraint("ck_congviec_trangthai", "trangthai IN ('CanLam', 'DangLam', 'ChoDuyet', 'HoanThanh')");
                    table.ForeignKey(
                        name: "congviec_magiaidoan_fkey",
                        column: x => x.magiaidoan,
                        principalTable: "giaidoan",
                        principalColumn: "magiaidoan",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "congviec_manguoinhan_fkey",
                        column: x => x.manguoinhan,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "congviec_manguoitao_fkey",
                        column: x => x.manguoitao,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "thanhviennhom",
                columns: table => new
                {
                    mathanhvien = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    manhom = table.Column<int>(type: "integer", nullable: false),
                    madot = table.Column<int>(type: "integer", nullable: false),
                    masinhvien = table.Column<int>(type: "integer", nullable: false),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ngaymoi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngaythamgia = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ngayroi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    manguoimoi = table.Column<int>(type: "integer", nullable: true),
                    manguoiduyetroi = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_thanhviennhom", x => x.mathanhvien);
                    table.CheckConstraint("ck_thanhviennhom_trangthai", "trangthai IN ('ChoXacNhan', 'DaVao', 'DaRoi', 'TuChoi')");
                    table.ForeignKey(
                        name: "fk_tvn_nhom_dot",
                        columns: x => new { x.manhom, x.madot },
                        principalTable: "nhomsinhvien",
                        principalColumns: new[] { "manhom", "madot" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "thanhviennhom_manguoiduyetroi_fkey",
                        column: x => x.manguoiduyetroi,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "thanhviennhom_manguoimoi_fkey",
                        column: x => x.manguoimoi,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "thanhviennhom_masinhvien_fkey",
                        column: x => x.masinhvien,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "nghiemthu",
                columns: table => new
                {
                    manghiemthu = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    lannghiemthu = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    ketqua = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    manguoidanhgia = table.Column<int>(type: "integer", nullable: true),
                    lydokhongdat = table.Column<string>(type: "text", nullable: true),
                    nguyennhankhongdat = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    nhanxet = table.Column<string>(type: "text", nullable: true),
                    mabienban = table.Column<int>(type: "integer", nullable: true),
                    ngaydanhgia = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    ngaychot = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nghiemthu", x => x.manghiemthu);
                    table.CheckConstraint("ck_nghiemthu_ketqua", "ketqua IN ('Dat', 'KhongDat')");
                    table.CheckConstraint("ck_nghiemthu_khongdat", "ketqua = 'Dat' OR (lydokhongdat IS NOT NULL AND nguyennhankhongdat IS NOT NULL)");
                    table.CheckConstraint("ck_nghiemthu_lannghiemthu", "lannghiemthu >= 1");
                    table.CheckConstraint("ck_nghiemthu_nguyennhan", "nguyennhankhongdat IN ('KhongDatSauPhucKhao', 'QuaHanChinhSua', 'QuaHanNopHoSo', 'KhoaNghiemThuKhongDat')");
                    table.ForeignKey(
                        name: "nghiemthu_mabienban_fkey",
                        column: x => x.mabienban,
                        principalTable: "tailieu",
                        principalColumn: "matailieu",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "nghiemthu_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "nghiemthu_manguoidanhgia_fkey",
                        column: x => x.manguoidanhgia,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "phanbientailieu",
                columns: table => new
                {
                    maphanbien = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    matailieu = table.Column<int>(type: "integer", nullable: false),
                    manguoiphanbien = table.Column<int>(type: "integer", nullable: false),
                    buocduyet = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    sovong = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    ketqua = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    nhanxet = table.Column<string>(type: "text", nullable: true),
                    thoigian = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phanbientailieu", x => x.maphanbien);
                    table.CheckConstraint("ck_phanbientailieu_buocduyet", "buocduyet IN ('GVHDKiemTra', 'GVPBPhanBien', 'KhoaXacNhan')");
                    table.CheckConstraint("ck_phanbientailieu_ketqua", "ketqua IN ('Dat', 'YeuCauSua', 'KhongDat', 'Duyet', 'TuChoi')");
                    table.CheckConstraint("ck_phanbientailieu_sovong", "sovong >= 1");
                    table.ForeignKey(
                        name: "phanbientailieu_manguoiphanbien_fkey",
                        column: x => x.manguoiphanbien,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "phanbientailieu_matailieu_fkey",
                        column: x => x.matailieu,
                        principalTable: "tailieu",
                        principalColumn: "matailieu",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "binhluan",
                columns: table => new
                {
                    mabinhluan = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    manguoiviet = table.Column<int>(type: "integer", nullable: false),
                    matailieu = table.Column<int>(type: "integer", nullable: true),
                    macongviec = table.Column<int>(type: "integer", nullable: true),
                    mabinhluancha = table.Column<int>(type: "integer", nullable: true),
                    noidung = table.Column<string>(type: "text", nullable: false),
                    daan = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    manguoian = table.Column<int>(type: "integer", nullable: true),
                    lydoan = table.Column<string>(type: "text", nullable: true),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_binhluan", x => x.mabinhluan);
                    table.CheckConstraint("ck_binhluan_an", "daan = FALSE OR (manguoian IS NOT NULL AND lydoan IS NOT NULL)");
                    table.CheckConstraint("ck_binhluan_doi_tuong", "matailieu IS NULL OR macongviec IS NULL");
                    table.ForeignKey(
                        name: "binhluan_mabinhluancha_fkey",
                        column: x => x.mabinhluancha,
                        principalTable: "binhluan",
                        principalColumn: "mabinhluan",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "binhluan_macongviec_fkey",
                        column: x => x.macongviec,
                        principalTable: "congviec",
                        principalColumn: "macongviec",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "binhluan_madetai_fkey",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "binhluan_manguoian_fkey",
                        column: x => x.manguoian,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "binhluan_manguoiviet_fkey",
                        column: x => x.manguoiviet,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "binhluan_matailieu_fkey",
                        column: x => x.matailieu,
                        principalTable: "tailieu",
                        principalColumn: "matailieu",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "camdangky",
                columns: table => new
                {
                    macam = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    masinhvien = table.Column<int>(type: "integer", nullable: false),
                    madetai = table.Column<int>(type: "integer", nullable: false),
                    madotphatsinh = table.Column<int>(type: "integer", nullable: false),
                    madotbatdau = table.Column<int>(type: "integer", nullable: true),
                    sodotbicam = table.Column<int>(type: "integer", nullable: false),
                    trangthai = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    manguoimientru = table.Column<int>(type: "integer", nullable: true),
                    lydomientru = table.Column<string>(type: "text", nullable: true),
                    ngaymientru = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ngaytao = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    manghiemthu = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_camdangky", x => x.macam);
                    table.CheckConstraint("ck_camdangky_trangthai", "trangthai IN ('ChoHieuLuc', 'DangHieuLuc', 'HetHieuLuc', 'MienTru')");
                    table.ForeignKey(
                        name: "fk_camdangky_detai",
                        column: x => x.madetai,
                        principalTable: "detai",
                        principalColumn: "madetai",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_camdangky_dot_batdau",
                        column: x => x.madotbatdau,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_camdangky_dot_phatsinh",
                        column: x => x.madotphatsinh,
                        principalTable: "dotdangky",
                        principalColumn: "madot",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_camdangky_nghiemthu",
                        column: x => x.manghiemthu,
                        principalTable: "nghiemthu",
                        principalColumn: "manghiemthu",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_camdangky_nguoimientru",
                        column: x => x.manguoimientru,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_camdangky_sinhvien",
                        column: x => x.masinhvien,
                        principalTable: "nguoidung",
                        principalColumn: "manguoidung",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_binhluan_mabinhluancha",
                table: "binhluan",
                column: "mabinhluancha");

            migrationBuilder.CreateIndex(
                name: "IX_binhluan_macongviec",
                table: "binhluan",
                column: "macongviec");

            migrationBuilder.CreateIndex(
                name: "IX_binhluan_madetai",
                table: "binhluan",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_binhluan_manguoian",
                table: "binhluan",
                column: "manguoian");

            migrationBuilder.CreateIndex(
                name: "IX_binhluan_manguoiviet",
                table: "binhluan",
                column: "manguoiviet");

            migrationBuilder.CreateIndex(
                name: "IX_binhluan_matailieu",
                table: "binhluan",
                column: "matailieu");

            migrationBuilder.CreateIndex(
                name: "IX_camdangky_madetai",
                table: "camdangky",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_camdangky_madotbatdau",
                table: "camdangky",
                column: "madotbatdau");

            migrationBuilder.CreateIndex(
                name: "IX_camdangky_madotphatsinh",
                table: "camdangky",
                column: "madotphatsinh");

            migrationBuilder.CreateIndex(
                name: "IX_camdangky_manghiemthu",
                table: "camdangky",
                column: "manghiemthu");

            migrationBuilder.CreateIndex(
                name: "IX_camdangky_manguoimientru",
                table: "camdangky",
                column: "manguoimientru");

            migrationBuilder.CreateIndex(
                name: "IX_camdangky_masinhvien",
                table: "camdangky",
                column: "masinhvien");

            migrationBuilder.CreateIndex(
                name: "IX_cauhinhdot_madot",
                table: "cauhinhdot",
                column: "madot",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_congviec_magiaidoan",
                table: "congviec",
                column: "magiaidoan");

            migrationBuilder.CreateIndex(
                name: "IX_congviec_manguoinhan",
                table: "congviec",
                column: "manguoinhan");

            migrationBuilder.CreateIndex(
                name: "IX_congviec_manguoitao",
                table: "congviec",
                column: "manguoitao");

            migrationBuilder.CreateIndex(
                name: "IX_detai_madot",
                table: "detai",
                column: "madot");

            migrationBuilder.CreateIndex(
                name: "IX_detai_manguoitao",
                table: "detai",
                column: "manguoitao");

            migrationBuilder.CreateIndex(
                name: "IX_dotdangky_manguoitao",
                table: "dotdangky",
                column: "manguoitao");

            migrationBuilder.CreateIndex(
                name: "IX_dotdangky_thutukichhoat",
                table: "dotdangky",
                column: "thutukichhoat",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_giaidoan_madetai",
                table: "giaidoan",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_giaidoan_manguoitao",
                table: "giaidoan",
                column: "manguoitao");

            migrationBuilder.CreateIndex(
                name: "IX_hoidong_madot",
                table: "hoidong",
                column: "madot");

            migrationBuilder.CreateIndex(
                name: "IX_hoidong_manguoitao",
                table: "hoidong",
                column: "manguoitao");

            migrationBuilder.CreateIndex(
                name: "IX_lichbaove_mahoidong",
                table: "lichbaove",
                column: "mahoidong");

            migrationBuilder.CreateIndex(
                name: "IX_lichbaove_manguoichotdiem",
                table: "lichbaove",
                column: "manguoichotdiem");

            migrationBuilder.CreateIndex(
                name: "IX_lichbaove_manguoixacnhanchinhsua",
                table: "lichbaove",
                column: "manguoixacnhanchinhsua");

            migrationBuilder.CreateIndex(
                name: "uq_lich_detai_lan",
                table: "lichbaove",
                columns: new[] { "madetai", "lanbaove" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_mauthongbao_manguoicapnhat",
                table: "mauthongbao",
                column: "manguoicapnhat");

            migrationBuilder.CreateIndex(
                name: "uq_mau",
                table: "mauthongbao",
                columns: new[] { "loaithongbao", "kenhgui" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_mau_khoa",
                table: "mauthongbao",
                columns: new[] { "mamau", "loaithongbao", "kenhgui" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_mocthoigian_madot",
                table: "mocthoigian",
                column: "madot");

            migrationBuilder.CreateIndex(
                name: "IX_nghiemthu_mabienban",
                table: "nghiemthu",
                column: "mabienban");

            migrationBuilder.CreateIndex(
                name: "IX_nghiemthu_manguoidanhgia",
                table: "nghiemthu",
                column: "manguoidanhgia");

            migrationBuilder.CreateIndex(
                name: "uq_nghiemthu",
                table: "nghiemthu",
                columns: new[] { "madetai", "lannghiemthu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_nguoidung_email",
                table: "nguoidung",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_nguoidung_maso",
                table: "nguoidung",
                column: "maso",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_nhatkyhethong_madetai",
                table: "nhatkyhethong",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_nhatkyhethong_manguoidung",
                table: "nhatkyhethong",
                column: "manguoidung");

            migrationBuilder.CreateIndex(
                name: "IX_nhomsinhvien_madetai",
                table: "nhomsinhvien",
                column: "madetai",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_nhomsinhvien_madot",
                table: "nhomsinhvien",
                column: "madot");

            migrationBuilder.CreateIndex(
                name: "IX_nhomsinhvien_matruongnhom",
                table: "nhomsinhvien",
                column: "matruongnhom");

            migrationBuilder.CreateIndex(
                name: "IX_phanbientailieu_manguoiphanbien",
                table: "phanbientailieu",
                column: "manguoiphanbien");

            migrationBuilder.CreateIndex(
                name: "IX_phanbientailieu_matailieu",
                table: "phanbientailieu",
                column: "matailieu");

            migrationBuilder.CreateIndex(
                name: "IX_phienbandetai_manguoisua",
                table: "phienbandetai",
                column: "manguoisua");

            migrationBuilder.CreateIndex(
                name: "uq_phienban",
                table: "phienbandetai",
                columns: new[] { "madetai", "sophienban" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tailieu_madetai",
                table: "tailieu",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_tailieu_manguoinop",
                table: "tailieu",
                column: "manguoinop");

            migrationBuilder.CreateIndex(
                name: "IX_tailieu_matailieuthaythe",
                table: "tailieu",
                column: "matailieuthaythe");

            migrationBuilder.CreateIndex(
                name: "IX_thanhvienhoidong_magiangvien",
                table: "thanhvienhoidong",
                column: "magiangvien");

            migrationBuilder.CreateIndex(
                name: "IX_thanhviennhom_manguoiduyetroi",
                table: "thanhviennhom",
                column: "manguoiduyetroi");

            migrationBuilder.CreateIndex(
                name: "IX_thanhviennhom_manguoimoi",
                table: "thanhviennhom",
                column: "manguoimoi");

            migrationBuilder.CreateIndex(
                name: "IX_thanhviennhom_manhom_madot",
                table: "thanhviennhom",
                columns: new[] { "manhom", "madot" });

            migrationBuilder.CreateIndex(
                name: "ux_tvn_khong_moi_trung",
                table: "thanhviennhom",
                columns: new[] { "manhom", "masinhvien" },
                unique: true,
                filter: "\"trangthai\" IN ('ChoXacNhan', 'DaVao')");

            migrationBuilder.CreateIndex(
                name: "ux_tvn_mot_nhom_moi_dot",
                table: "thanhviennhom",
                columns: new[] { "masinhvien", "madot" },
                unique: true,
                filter: "\"trangthai\" = 'DaVao'");

            migrationBuilder.CreateIndex(
                name: "IX_thongbao_mamoc",
                table: "thongbao",
                column: "mamoc");

            migrationBuilder.CreateIndex(
                name: "IX_thongbao_manguoidung",
                table: "thongbao",
                column: "manguoidung");

            migrationBuilder.CreateIndex(
                name: "IX_tieuchirubric_madot",
                table: "tieuchirubric",
                column: "madot");

            migrationBuilder.CreateIndex(
                name: "IX_vaitrogiangvien_madetai",
                table: "vaitrogiangvien",
                column: "madetai");

            migrationBuilder.CreateIndex(
                name: "IX_vaitrogiangvien_magiangvien",
                table: "vaitrogiangvien",
                column: "magiangvien");

            migrationBuilder.CreateIndex(
                name: "IX_vaitrogiangvien_manguoiphancong",
                table: "vaitrogiangvien",
                column: "manguoiphancong");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "binhluan");

            migrationBuilder.DropTable(
                name: "camdangky");

            migrationBuilder.DropTable(
                name: "cauhinhdot");

            migrationBuilder.DropTable(
                name: "lichbaove");

            migrationBuilder.DropTable(
                name: "mauthongbao");

            migrationBuilder.DropTable(
                name: "nhatkyhethong");

            migrationBuilder.DropTable(
                name: "phanbientailieu");

            migrationBuilder.DropTable(
                name: "phienbandetai");

            migrationBuilder.DropTable(
                name: "thanhvienhoidong");

            migrationBuilder.DropTable(
                name: "thanhviennhom");

            migrationBuilder.DropTable(
                name: "thongbao");

            migrationBuilder.DropTable(
                name: "tieuchirubric");

            migrationBuilder.DropTable(
                name: "vaitrogiangvien");

            migrationBuilder.DropTable(
                name: "congviec");

            migrationBuilder.DropTable(
                name: "nghiemthu");

            migrationBuilder.DropTable(
                name: "hoidong");

            migrationBuilder.DropTable(
                name: "nhomsinhvien");

            migrationBuilder.DropTable(
                name: "mocthoigian");

            migrationBuilder.DropTable(
                name: "giaidoan");

            migrationBuilder.DropTable(
                name: "tailieu");

            migrationBuilder.DropTable(
                name: "detai");

            migrationBuilder.DropTable(
                name: "dotdangky");

            migrationBuilder.DropTable(
                name: "nguoidung");
        }
    }
}
