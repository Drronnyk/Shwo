using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class MotDePasseOublie : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReinitialisationDemandeeLe",
                table: "utilisateurs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReinitialisationEmpreinte",
                table: "utilisateurs",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReinitialisationExpireLe",
                table: "utilisateurs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_ReinitialisationEmpreinte",
                table: "utilisateurs",
                column: "ReinitialisationEmpreinte",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_ReinitialisationEmpreinte",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "ReinitialisationDemandeeLe",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "ReinitialisationEmpreinte",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "ReinitialisationExpireLe",
                table: "utilisateurs");
        }
    }
}
