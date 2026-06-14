using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BOMCraft.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddManufacturedPartMachineUsage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ManufacturedPartMachineUsages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManufacturedPartId = table.Column<Guid>(type: "uuid", nullable: false),
                    MachineProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    DurationMinutes = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturedPartMachineUsages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ManufacturedPartMachineUsages_MachineProfiles_MachineProfil~",
                        column: x => x.MachineProfileId,
                        principalTable: "MachineProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ManufacturedPartMachineUsages_ManufacturedParts_Manufacture~",
                        column: x => x.ManufacturedPartId,
                        principalTable: "ManufacturedParts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturedPartMachineUsages_MachineProfileId",
                table: "ManufacturedPartMachineUsages",
                column: "MachineProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturedPartMachineUsages_ManufacturedPartId",
                table: "ManufacturedPartMachineUsages",
                column: "ManufacturedPartId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ManufacturedPartMachineUsages");
        }
    }
}
