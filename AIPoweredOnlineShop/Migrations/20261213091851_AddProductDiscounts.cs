using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AIPoweredOnlineShop.Migrations
{
    /// <inheritdoc />
    public partial class AddProductDiscounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "DiscountEndDate",
                table: "Products",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DiscountPercentage",
                table: "Products",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DiscountStartDate",
                table: "Products",
                type: "date",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Products_Discount",
                table: "Products",
                sql: "(\"DiscountPercentage\" IS NULL AND \"DiscountStartDate\" IS NULL AND \"DiscountEndDate\" IS NULL)\r\nOR (\"DiscountPercentage\" IS NOT NULL AND \"DiscountPercentage\" BETWEEN 1 AND 99\r\n    AND \"DiscountStartDate\" IS NOT NULL AND \"DiscountEndDate\" IS NOT NULL\r\n    AND (\"DiscountEndDate\" - \"DiscountStartDate\") BETWEEN 0 AND 6)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Products_Discount",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "DiscountEndDate",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "DiscountPercentage",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "DiscountStartDate",
                table: "Products");
        }
    }
}
