using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class RattacherAuxCentres : Migration
    {
        /// <summary>
        /// Le centre qui reçoit toutes les données d'avant les centres. Un identifiant fixe : la migration
        /// donne le même résultat sur chaque base, et on le retrouve facilement en cas de besoin.
        /// </summary>
        private const string CentreHistorique = "019b2500-0000-7000-8000-000000000001";

        private static readonly string[] Tables =
        [
            "utilisateurs", "sites", "langues", "tarifs", "apprenants", "inscriptions", "echeances", "paiements", "membres_personnel",
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_langues_Code",
                table: "langues");

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "utilisateurs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "tarifs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "sites",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "paiements",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "membres_personnel",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "langues",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "inscriptions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "echeances",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CentreId",
                table: "apprenants",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // Une base déjà utilisée (comptes, sites…) : tout ce qui existe va au centre BingDeutsch.
            // Une base neuve reste vide : le premier centre naîtra avec le premier directeur.
            migrationBuilder.Sql($"""
                INSERT INTO centres ("Id", "Nom", "CreeLe", "Actif")
                SELECT '{CentreHistorique}', 'BingDeutsch', now(), true
                WHERE EXISTS (SELECT 1 FROM utilisateurs) OR EXISTS (SELECT 1 FROM sites)
                   OR EXISTS (SELECT 1 FROM langues) OR EXISTS (SELECT 1 FROM membres_personnel);
                """);

            foreach (string table in Tables)
            {
                migrationBuilder.Sql($"""UPDATE {table} SET "CentreId" = '{CentreHistorique}';""");
            }

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_CentreId",
                table: "utilisateurs",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_tarifs_CentreId",
                table: "tarifs",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_sites_CentreId",
                table: "sites",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_paiements_CentreId",
                table: "paiements",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_membres_personnel_CentreId",
                table: "membres_personnel",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_langues_CentreId",
                table: "langues",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_langues_CentreId_Code",
                table: "langues",
                columns: new[] { "CentreId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_CentreId",
                table: "inscriptions",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_echeances_CentreId",
                table: "echeances",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_apprenants_CentreId",
                table: "apprenants",
                column: "CentreId");

            migrationBuilder.AddForeignKey(
                name: "FK_apprenants_centres_CentreId",
                table: "apprenants",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_echeances_centres_CentreId",
                table: "echeances",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_inscriptions_centres_CentreId",
                table: "inscriptions",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_langues_centres_CentreId",
                table: "langues",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_membres_personnel_centres_CentreId",
                table: "membres_personnel",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_paiements_centres_CentreId",
                table: "paiements",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sites_centres_CentreId",
                table: "sites",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_tarifs_centres_CentreId",
                table: "tarifs",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_utilisateurs_centres_CentreId",
                table: "utilisateurs",
                column: "CentreId",
                principalTable: "centres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_apprenants_centres_CentreId",
                table: "apprenants");

            migrationBuilder.DropForeignKey(
                name: "FK_echeances_centres_CentreId",
                table: "echeances");

            migrationBuilder.DropForeignKey(
                name: "FK_inscriptions_centres_CentreId",
                table: "inscriptions");

            migrationBuilder.DropForeignKey(
                name: "FK_langues_centres_CentreId",
                table: "langues");

            migrationBuilder.DropForeignKey(
                name: "FK_membres_personnel_centres_CentreId",
                table: "membres_personnel");

            migrationBuilder.DropForeignKey(
                name: "FK_paiements_centres_CentreId",
                table: "paiements");

            migrationBuilder.DropForeignKey(
                name: "FK_sites_centres_CentreId",
                table: "sites");

            migrationBuilder.DropForeignKey(
                name: "FK_tarifs_centres_CentreId",
                table: "tarifs");

            migrationBuilder.DropForeignKey(
                name: "FK_utilisateurs_centres_CentreId",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_CentreId",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_tarifs_CentreId",
                table: "tarifs");

            migrationBuilder.DropIndex(
                name: "IX_sites_CentreId",
                table: "sites");

            migrationBuilder.DropIndex(
                name: "IX_paiements_CentreId",
                table: "paiements");

            migrationBuilder.DropIndex(
                name: "IX_membres_personnel_CentreId",
                table: "membres_personnel");

            migrationBuilder.DropIndex(
                name: "IX_langues_CentreId",
                table: "langues");

            migrationBuilder.DropIndex(
                name: "IX_langues_CentreId_Code",
                table: "langues");

            migrationBuilder.DropIndex(
                name: "IX_inscriptions_CentreId",
                table: "inscriptions");

            migrationBuilder.DropIndex(
                name: "IX_echeances_CentreId",
                table: "echeances");

            migrationBuilder.DropIndex(
                name: "IX_apprenants_CentreId",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "tarifs");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "sites");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "paiements");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "langues");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "echeances");

            migrationBuilder.DropColumn(
                name: "CentreId",
                table: "apprenants");

            migrationBuilder.CreateIndex(
                name: "IX_langues_Code",
                table: "langues",
                column: "Code",
                unique: true);
        }
    }
}
