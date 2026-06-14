using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BOMCraft.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLegacyComponents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remap BomLineType enum: Subassembly=0, PurchasedPart=1, ManufacturedPart=2 (was 1,2,3).
            migrationBuilder.Sql("""
                UPDATE "BomNodes" SET "LineType" = 2 WHERE "LineType" = 3;
                UPDATE "BomNodes" SET "LineType" = 1 WHERE "LineType" = 2;
                UPDATE "BomNodes" SET "LineType" = 0 WHERE "LineType" = 1;
                UPDATE "BomNodes" SET "LineType" = 1 WHERE "LineType" = 0 AND "PurchasedPartId" IS NOT NULL;
                UPDATE "BomNodes" SET "LineType" = 2 WHERE "LineType" = 0 AND "ManufacturedPartId" IS NOT NULL;
                UPDATE "BomNodes" SET "LineType" = 0 WHERE "LineType" = 0 AND "SubassemblyId" IS NOT NULL;
                DELETE FROM "BomNodes" WHERE "LineType" = 0;
                DELETE FROM "WasteMargins" WHERE "Scope" = 1;
                UPDATE "WasteMargins" SET "Scope" = 1 WHERE "Scope" = 2;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_BomNodes_Components_ComponentId",
                table: "BomNodes");

            migrationBuilder.DropForeignKey(
                name: "FK_ConfigurationLines_SupplierListings_SupplierListingId",
                table: "ConfigurationLines");

            migrationBuilder.DropForeignKey(
                name: "FK_WasteMargins_Components_ComponentId",
                table: "WasteMargins");

            migrationBuilder.DropTable(
                name: "SupplierListings");

            migrationBuilder.DropTable(
                name: "Components");

            migrationBuilder.DropIndex(
                name: "IX_WasteMargins_ComponentId",
                table: "WasteMargins");

            migrationBuilder.DropIndex(
                name: "IX_ConfigurationLines_SupplierListingId",
                table: "ConfigurationLines");

            migrationBuilder.DropIndex(
                name: "IX_BomNodes_ComponentId",
                table: "BomNodes");

            migrationBuilder.DropColumn(
                name: "ComponentId",
                table: "WasteMargins");

            migrationBuilder.DropColumn(
                name: "SupplierListingId",
                table: "ConfigurationLines");

            migrationBuilder.DropColumn(
                name: "ComponentId",
                table: "BomNodes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ComponentId",
                table: "WasteMargins",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SupplierListingId",
                table: "ConfigurationLines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ComponentId",
                table: "BomNodes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Components",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DefaultSourcingType = table.Column<int>(type: "integer", nullable: false),
                    DefaultUnit = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    MaterialCostPolicyDefault = table.Column<int>(type: "integer", nullable: false),
                    MaterialUnit = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Components", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SupplierListings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ComponentId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    EstimatedDeliveryDays = table.Column<int>(type: "integer", nullable: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    MinimumOrderQuantity = table.Column<int>(type: "integer", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    PackCount = table.Column<decimal>(type: "numeric", nullable: false),
                    Price = table.Column<decimal>(type: "numeric", nullable: false),
                    PriceBreakLabel = table.Column<string>(type: "text", nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    ShippingCost = table.Column<decimal>(type: "numeric", nullable: false),
                    SupplierName = table.Column<string>(type: "text", nullable: false),
                    UnitsPerPack = table.Column<decimal>(type: "numeric", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SupplierListings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SupplierListings_Components_ComponentId",
                        column: x => x.ComponentId,
                        principalTable: "Components",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WasteMargins_ComponentId",
                table: "WasteMargins",
                column: "ComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_ConfigurationLines_SupplierListingId",
                table: "ConfigurationLines",
                column: "SupplierListingId");

            migrationBuilder.CreateIndex(
                name: "IX_BomNodes_ComponentId",
                table: "BomNodes",
                column: "ComponentId");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierListings_ComponentId",
                table: "SupplierListings",
                column: "ComponentId");

            migrationBuilder.AddForeignKey(
                name: "FK_BomNodes_Components_ComponentId",
                table: "BomNodes",
                column: "ComponentId",
                principalTable: "Components",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ConfigurationLines_SupplierListings_SupplierListingId",
                table: "ConfigurationLines",
                column: "SupplierListingId",
                principalTable: "SupplierListings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_WasteMargins_Components_ComponentId",
                table: "WasteMargins",
                column: "ComponentId",
                principalTable: "Components",
                principalColumn: "Id");
        }
    }
}
