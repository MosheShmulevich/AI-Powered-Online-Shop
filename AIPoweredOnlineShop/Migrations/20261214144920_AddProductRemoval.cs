using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AIPoweredOnlineShop.Migrations
{
    /// <inheritdoc />
    public partial class AddProductRemoval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsRemoved",
                table: "Products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_RemovedInactive",
                table: "Products",
                sql: "NOT (\"IsRemoved\" AND \"IsActive\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_RemovedInactive",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsRemoved",
                table: "Products");
        }
    }
}
