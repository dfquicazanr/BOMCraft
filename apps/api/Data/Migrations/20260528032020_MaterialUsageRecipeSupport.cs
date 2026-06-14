using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BOMCraft.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MaterialUsageRecipeSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MaterialUsages_BomNodeId",
                table: "MaterialUsages");

            migrationBuilder.AlterColumn<Guid>(
                name: "BomNodeId",
                table: "MaterialUsages",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateIndex(
                name: "IX_MaterialUsages_BomNodeId",
                table: "MaterialUsages",
                column: "BomNodeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MaterialUsages_BomNodeId",
                table: "MaterialUsages");

            migrationBuilder.AlterColumn<Guid>(
                name: "BomNodeId",
                table: "MaterialUsages",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaterialUsages_BomNodeId",
                table: "MaterialUsages",
                column: "BomNodeId",
                unique: true);
        }
    }
}
