using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BOMCraft.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddListingPriceTiersAndBuildQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BuildQuantity",
                table: "ProductionConfigurations",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "PurchasedPartListingPriceTiers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchasedPartListingId = table.Column<Guid>(type: "uuid", nullable: false),
                    MinOrderQuantity = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric", nullable: false),
                    Label = table.Column<string>(type: "text", nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchasedPartListingPriceTiers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchasedPartListingPriceTiers_PurchasedPartListings_Purcha~",
                        column: x => x.PurchasedPartListingId,
                        principalTable: "PurchasedPartListings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PurchasedPartListingPriceTiers_PurchasedPartListingId",
                table: "PurchasedPartListingPriceTiers",
                column: "PurchasedPartListingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PurchasedPartListingPriceTiers");

            migrationBuilder.DropColumn(
                name: "BuildQuantity",
                table: "ProductionConfigurations");
        }
    }
}
