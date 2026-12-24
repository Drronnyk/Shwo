using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class AbonnementsDesCentres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "AbonnementDebut",
                table: "centres",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "AbonnementFin",
                table: "centres",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DernierRappelLe",
                table: "centres",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ForfaitId",
                table: "centres",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_centres_ForfaitId",
                table: "centres",
                column: "ForfaitId");

            migrationBuilder.AddForeignKey(
                name: "FK_centres_forfaits_ForfaitId",
                table: "centres",
                column: "ForfaitId",
                principalTable: "forfaits",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_centres_forfaits_ForfaitId",
                table: "centres");

            migrationBuilder.DropIndex(
                name: "IX_centres_ForfaitId",
                table: "centres");

            migrationBuilder.DropColumn(
                name: "AbonnementDebut",
                table: "centres");

            migrationBuilder.DropColumn(
                name: "AbonnementFin",
                table: "centres");

            migrationBuilder.DropColumn(
                name: "DernierRappelLe",
                table: "centres");

            migrationBuilder.DropColumn(
                name: "ForfaitId",
                table: "centres");
        }
    }
}
