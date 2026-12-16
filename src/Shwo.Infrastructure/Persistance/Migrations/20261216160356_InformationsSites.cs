using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    /// <summary>L'onglet Sites : adresse, téléphone, responsable, horaires (table sites_horaires) et fermeture d'un site.</summary>
    public partial class InformationsSites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Les sites qui existent déjà restent ouverts.
            migrationBuilder.AddColumn<bool>(
                name: "Actif",
                table: "sites",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Adresse",
                table: "sites",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResponsableId",
                table: "sites",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Telephone",
                table: "sites",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sites_horaires",
                columns: table => new
                {
                    Jour = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ouverture = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Fermeture = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sites_horaires", x => new { x.SiteId, x.Jour });
                    table.ForeignKey(
                        name: "FK_sites_horaires_sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sites_ResponsableId",
                table: "sites",
                column: "ResponsableId");

            migrationBuilder.AddForeignKey(
                name: "FK_sites_membres_personnel_ResponsableId",
                table: "sites",
                column: "ResponsableId",
                principalTable: "membres_personnel",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_sites_membres_personnel_ResponsableId",
                table: "sites");

            migrationBuilder.DropTable(
                name: "sites_horaires");

            migrationBuilder.DropIndex(
                name: "IX_sites_ResponsableId",
                table: "sites");

            migrationBuilder.DropColumn(
                name: "Actif",
                table: "sites");

            migrationBuilder.DropColumn(
                name: "Adresse",
                table: "sites");

            migrationBuilder.DropColumn(
                name: "ResponsableId",
                table: "sites");

            migrationBuilder.DropColumn(
                name: "Telephone",
                table: "sites");
        }
    }
}
