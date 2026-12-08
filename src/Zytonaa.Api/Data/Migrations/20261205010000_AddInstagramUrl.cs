using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Zytonaa.Api.Data;
#nullable disable
namespace Zytonaa.Api.Data.Migrations;
[DbContext(typeof(ZytonaaDbContext))]
[Migration("20261205010000_AddInstagramUrl")]
public partial class AddInstagramUrl : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<string>(name: "InstagramUrl", table: "MainInfos", nullable: true);
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn(name: "InstagramUrl", table: "MainInfos");
}
