using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BOMCraft.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SplitPartDomainAdditive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ManufacturedPartId",
                table: "MaterialUsages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MaterialId",
                table: "MaterialUsages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ManufacturedPartId",
                table: "BomNodes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PurchasedPartId",
                table: "BomNodes",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ManufacturedParts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Unit = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturedParts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Materials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Unit = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Materials", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PurchasedParts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkspaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Unit = table.Column<string>(type: "text", nullable: false),
                    Sku = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchasedParts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MaterialListings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MaterialId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierName = table.Column<string>(type: "text", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: true),
                    Price = table.Column<decimal>(type: "numeric", nullable: false),
                    ShippingCost = table.Column<decimal>(type: "numeric", nullable: false),
                    PackCount = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitsPerPack = table.Column<decimal>(type: "numeric", nullable: false),
                    MinimumOrderQuantity = table.Column<int>(type: "integer", nullable: true),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    PriceBreakLabel = table.Column<string>(type: "text", nullable: true),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaterialListings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaterialListings_Materials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "Materials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PurchasedPartListings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchasedPartId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierName = table.Column<string>(type: "text", nullable: false),
                    Url = table.Column<string>(type: "text", nullable: true),
                    Price = table.Column<decimal>(type: "numeric", nullable: false),
                    ShippingCost = table.Column<decimal>(type: "numeric", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchasedPartListings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchasedPartListings_PurchasedParts_PurchasedPartId",
                        column: x => x.PurchasedPartId,
                        principalTable: "PurchasedParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaterialUsages_ManufacturedPartId",
                table: "MaterialUsages",
                column: "ManufacturedPartId");

            migrationBuilder.CreateIndex(
                name: "IX_MaterialUsages_MaterialId",
                table: "MaterialUsages",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_BomNodes_ManufacturedPartId",
                table: "BomNodes",
                column: "ManufacturedPartId");

            migrationBuilder.CreateIndex(
                name: "IX_BomNodes_PurchasedPartId",
                table: "BomNodes",
                column: "PurchasedPartId");

            migrationBuilder.CreateIndex(
                name: "IX_MaterialListings_MaterialId",
                table: "MaterialListings",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchasedPartListings_PurchasedPartId",
                table: "PurchasedPartListings",
                column: "PurchasedPartId");

            migrationBuilder.Sql("""
                INSERT INTO "PurchasedParts" ("Id","WorkspaceId","Name","Description","Unit","Sku","CreatedAt","UpdatedAt")
                SELECT c."Id", c."WorkspaceId", c."Name", c."Description", c."DefaultUnit", c."Sku", c."CreatedAt", c."UpdatedAt"
                FROM "Components" c
                WHERE c."DefaultSourcingType" = 0;

                INSERT INTO "ManufacturedParts" ("Id","WorkspaceId","Name","Description","Unit","CreatedAt","UpdatedAt")
                SELECT c."Id", c."WorkspaceId", c."Name", c."Description", c."DefaultUnit", c."CreatedAt", c."UpdatedAt"
                FROM "Components" c
                WHERE c."DefaultSourcingType" = 1;

                INSERT INTO "Materials" ("Id","WorkspaceId","Name","Unit","Notes","CreatedAt")
                SELECT c."Id", c."WorkspaceId", c."Name", c."MaterialUnit", c."Description", c."CreatedAt"
                FROM "Components" c
                WHERE c."DefaultSourcingType" = 1;

                INSERT INTO "PurchasedPartListings" ("Id","PurchasedPartId","SupplierName","Url","Price","ShippingCost","Quantity","Currency","IsDefault")
                SELECT s."Id", s."ComponentId", s."SupplierName", s."Url", s."Price", s."ShippingCost", s."Quantity", s."Currency", s."IsDefault"
                FROM "SupplierListings" s
                INNER JOIN "Components" c ON c."Id" = s."ComponentId"
                WHERE c."DefaultSourcingType" = 0;

                INSERT INTO "MaterialListings" ("Id","MaterialId","SupplierName","Url","Price","ShippingCost","PackCount","UnitsPerPack","MinimumOrderQuantity","Currency","PriceBreakLabel","IsDefault")
                SELECT s."Id", s."ComponentId", s."SupplierName", s."Url", s."Price", s."ShippingCost", s."PackCount", s."UnitsPerPack", s."MinimumOrderQuantity", s."Currency", s."PriceBreakLabel", s."IsDefault"
                FROM "SupplierListings" s
                INNER JOIN "Components" c ON c."Id" = s."ComponentId"
                WHERE c."DefaultSourcingType" = 1;

                UPDATE "BomNodes" b
                SET "PurchasedPartId" = b."ComponentId",
                    "LineType" = 2
                FROM "Components" c
                WHERE b."ComponentId" = c."Id"
                  AND b."LineType" = 0
                  AND c."DefaultSourcingType" = 0;

                UPDATE "BomNodes" b
                SET "ManufacturedPartId" = b."ComponentId",
                    "LineType" = 3
                FROM "Components" c
                WHERE b."ComponentId" = c."Id"
                  AND b."LineType" = 0
                  AND c."DefaultSourcingType" = 1;

                UPDATE "MaterialUsages" mu
                SET "ManufacturedPartId" = b."ManufacturedPartId",
                    "MaterialId" = b."ComponentId"
                FROM "BomNodes" b
                WHERE mu."BomNodeId" = b."Id"
                  AND b."ManufacturedPartId" IS NOT NULL;
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_BomNodes_ManufacturedParts_ManufacturedPartId",
                table: "BomNodes",
                column: "ManufacturedPartId",
                principalTable: "ManufacturedParts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BomNodes_PurchasedParts_PurchasedPartId",
                table: "BomNodes",
                column: "PurchasedPartId",
                principalTable: "PurchasedParts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MaterialUsages_ManufacturedParts_ManufacturedPartId",
                table: "MaterialUsages",
                column: "ManufacturedPartId",
                principalTable: "ManufacturedParts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MaterialUsages_Materials_MaterialId",
                table: "MaterialUsages",
                column: "MaterialId",
                principalTable: "Materials",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BomNodes_ManufacturedParts_ManufacturedPartId",
                table: "BomNodes");

            migrationBuilder.DropForeignKey(
                name: "FK_BomNodes_PurchasedParts_PurchasedPartId",
                table: "BomNodes");

            migrationBuilder.DropForeignKey(
                name: "FK_MaterialUsages_ManufacturedParts_ManufacturedPartId",
                table: "MaterialUsages");

            migrationBuilder.DropForeignKey(
                name: "FK_MaterialUsages_Materials_MaterialId",
                table: "MaterialUsages");

            migrationBuilder.DropTable(
                name: "ManufacturedParts");

            migrationBuilder.DropTable(
                name: "MaterialListings");

            migrationBuilder.DropTable(
                name: "PurchasedPartListings");

            migrationBuilder.DropTable(
                name: "Materials");

            migrationBuilder.DropTable(
                name: "PurchasedParts");

            migrationBuilder.DropIndex(
                name: "IX_MaterialUsages_ManufacturedPartId",
                table: "MaterialUsages");

            migrationBuilder.DropIndex(
                name: "IX_MaterialUsages_MaterialId",
                table: "MaterialUsages");

            migrationBuilder.DropIndex(
                name: "IX_BomNodes_ManufacturedPartId",
                table: "BomNodes");

            migrationBuilder.DropIndex(
                name: "IX_BomNodes_PurchasedPartId",
                table: "BomNodes");

            migrationBuilder.DropColumn(
                name: "ManufacturedPartId",
                table: "MaterialUsages");

            migrationBuilder.DropColumn(
                name: "MaterialId",
                table: "MaterialUsages");

            migrationBuilder.DropColumn(
                name: "ManufacturedPartId",
                table: "BomNodes");

            migrationBuilder.DropColumn(
                name: "PurchasedPartId",
                table: "BomNodes");
        }
    }
}
