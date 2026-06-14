using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BOMCraft.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddConfigurationSortOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "ProductionConfigurations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                WITH ordered AS (
                    SELECT "Id",
                           ROW_NUMBER() OVER (
                               PARTITION BY "ProductId", "VariantId"
                               ORDER BY "CreatedAt", "Name"
                           ) - 1 AS rn
                    FROM "ProductionConfigurations"
                )
                UPDATE "ProductionConfigurations" c
                SET "SortOrder" = o.rn
                FROM ordered o
                WHERE c."Id" = o."Id";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "ProductionConfigurations");
        }
    }
}
