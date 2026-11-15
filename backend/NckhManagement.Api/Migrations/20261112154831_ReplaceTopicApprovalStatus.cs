using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceTopicApprovalStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_detai_madot_trangthaiduyet",
                table: "detai");

            migrationBuilder.DropCheckConstraint(
                name: "ck_detai_trangthaiduyet",
                table: "detai");

            migrationBuilder.DropColumn(
                name: "trangthaiduyet",
                table: "detai");

            migrationBuilder.CreateIndex(
                name: "ix_detai_madot_trangthai",
                table: "detai",
                columns: new[] { "trangthai", "madot" },
                filter: "dahuy = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_detai_madot_trangthai",
                table: "detai");

            migrationBuilder.AddColumn<string>(
                name: "trangthaiduyet",
                table: "detai",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "ChoDuyet");

            migrationBuilder.CreateIndex(
                name: "ix_detai_madot_trangthaiduyet",
                table: "detai",
                columns: new[] { "trangthaiduyet", "madot" },
                filter: "dahuy = false");

            migrationBuilder.AddCheckConstraint(
                name: "ck_detai_trangthaiduyet",
                table: "detai",
                sql: "trangthaiduyet IN ('ChoDuyet', 'DaDuyet', 'TuChoi')");
        }
    }
}
