using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Zytonaa.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Step8BProductOrdering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_IsActive_DisplayOrder",
                table: "Products");

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsActive_DisplayOrder_NameAr",
                table: "Products",
                columns: new[] { "IsActive", "DisplayOrder", "NameAr" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_IsActive_DisplayOrder_NameAr",
                table: "Products");

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsActive_DisplayOrder",
                table: "Products",
                columns: new[] { "IsActive", "DisplayOrder" });
        }
    }
}
