using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Zytonaa.Api.Data;

#nullable disable
namespace Zytonaa.Api.Data.Migrations;

[DbContext(typeof(ZytonaaDbContext))]
[Migration("20261205000000_AddAdminPasswords")]
public partial class AddAdminPasswords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "PasswordHash", table: "AdminUsers", nullable: true);
        migrationBuilder.AddColumn<bool>(name: "MustChangePassword", table: "AdminUsers", nullable: false, defaultValue: true);
        migrationBuilder.AddColumn<string>(name: "Username", table: "AdminUsers", maxLength: 100, nullable: true);
        migrationBuilder.CreateIndex(name: "IX_AdminUsers_Username", table: "AdminUsers", column: "Username", unique: true, filter: "[Username] IS NOT NULL");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "PasswordHash", table: "AdminUsers");
        migrationBuilder.DropColumn(name: "MustChangePassword", table: "AdminUsers");
        migrationBuilder.DropIndex(name: "IX_AdminUsers_Username", table: "AdminUsers");
        migrationBuilder.DropColumn(name: "Username", table: "AdminUsers");
    }
}
