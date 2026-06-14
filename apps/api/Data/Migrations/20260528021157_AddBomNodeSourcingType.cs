using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BOMCraft.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddBomNodeSourcingType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SourcingType",
                table: "BomNodes",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SourcingType",
                table: "BomNodes");
        }
    }
}
