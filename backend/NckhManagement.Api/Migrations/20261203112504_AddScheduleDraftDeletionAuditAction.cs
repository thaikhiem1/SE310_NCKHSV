using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NckhManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduleDraftDeletionAuditAction : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_nhatkyhethong_hanhdong",
                table: "nhatkyhethong");

            migrationBuilder.AddCheckConstraint(
                name: "ck_nhatkyhethong_hanhdong",
                table: "nhatkyhethong",
                sql: "hanhdong IN ('LOGIN', 'LOGOUT', 'VIEW', 'ADD', 'UPDATE', 'CANCEL', 'LOCK', 'UNLOCK', 'AUTO_LOCK', 'DELETE', 'EXPORT', 'APPROVE', 'REJECT', 'XepLich.XemTruoc', 'XepLich.ChinhTay', 'XepLich.DuyetLich', 'XepLich.DoiLich', 'XepLich.XoaDuKien')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_nhatkyhethong_hanhdong",
                table: "nhatkyhethong");

            migrationBuilder.AddCheckConstraint(
                name: "ck_nhatkyhethong_hanhdong",
                table: "nhatkyhethong",
                sql: "hanhdong IN ('LOGIN', 'LOGOUT', 'VIEW', 'ADD', 'UPDATE', 'CANCEL', 'LOCK', 'UNLOCK', 'AUTO_LOCK', 'DELETE', 'EXPORT', 'APPROVE', 'REJECT', 'XepLich.XemTruoc', 'XepLich.ChinhTay', 'XepLich.DuyetLich', 'XepLich.DoiLich')");
        }
    }
}
