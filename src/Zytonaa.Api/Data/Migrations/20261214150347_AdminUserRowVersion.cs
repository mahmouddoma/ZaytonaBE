using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zytonaa.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdminUserRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            if (ActiveProvider.Contains("Sqlite"))
            {
                migrationBuilder.AddColumn<byte[]>(name: "Version", table: "AdminUsers", type: "BLOB", nullable: false, defaultValue: new byte[8]);
                return;
            }
            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "AdminUsers",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "AdminUsers");
        }
    }
}
