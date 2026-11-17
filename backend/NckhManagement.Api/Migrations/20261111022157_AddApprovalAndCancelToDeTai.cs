using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddApprovalAndCancelToDeTai : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "dahuy",
                table: "detai",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ngayhuy",
                table: "detai",
                type: "timestamp with time zone",
                nullable: true);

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
                name: "ck_detai_huy",
                table: "detai",
                sql: "dahuy = (ngayhuy IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_detai_trangthaiduyet",
                table: "detai",
                sql: "trangthaiduyet IN ('ChoDuyet', 'DaDuyet', 'TuChoi')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_detai_madot_trangthaiduyet",
                table: "detai");

            migrationBuilder.DropCheckConstraint(
                name: "ck_detai_huy",
                table: "detai");

            migrationBuilder.DropCheckConstraint(
                name: "ck_detai_trangthaiduyet",
                table: "detai");

            migrationBuilder.DropColumn(
                name: "dahuy",
                table: "detai");

            migrationBuilder.DropColumn(
                name: "ngayhuy",
                table: "detai");

            migrationBuilder.DropColumn(
                name: "trangthaiduyet",
                table: "detai");
        }
    }
}
