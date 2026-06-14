using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BOMCraft.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMaterialCostPoliciesAndBundles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PackCount",
                table: "SupplierListings",
                type: "numeric",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<string>(
                name: "PriceBreakLabel",
                table: "SupplierListings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitsPerPack",
                table: "SupplierListings",
                type: "numeric",
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<int>(
                name: "CostPolicyOverride",
                table: "MaterialUsages",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DefaultSourcingType",
                table: "Components",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MaterialCostPolicyDefault",
                table: "Components",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "MaterialUnit",
                table: "Components",
                type: "text",
                nullable: false,
                defaultValue: "g");

            migrationBuilder.Sql("""
                UPDATE "SupplierListings"
                SET "PackCount" = 1,
                    "UnitsPerPack" = CASE WHEN "Quantity" > 0 THEN "Quantity" ELSE 1 END
                WHERE "PackCount" <= 0 OR "UnitsPerPack" <= 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PackCount",
                table: "SupplierListings");

            migrationBuilder.DropColumn(
                name: "PriceBreakLabel",
                table: "SupplierListings");

            migrationBuilder.DropColumn(
                name: "UnitsPerPack",
                table: "SupplierListings");

            migrationBuilder.DropColumn(
                name: "CostPolicyOverride",
                table: "MaterialUsages");

            migrationBuilder.DropColumn(
                name: "DefaultSourcingType",
                table: "Components");

            migrationBuilder.DropColumn(
                name: "MaterialCostPolicyDefault",
                table: "Components");

            migrationBuilder.DropColumn(
                name: "MaterialUnit",
                table: "Components");
        }
    }
}
