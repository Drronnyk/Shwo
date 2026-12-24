using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class FactureApprenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PaiementId",
                table: "ventes_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ventes_documents_PaiementId",
                table: "ventes_documents",
                column: "PaiementId");

            migrationBuilder.AddForeignKey(
                name: "FK_ventes_documents_paiements_PaiementId",
                table: "ventes_documents",
                column: "PaiementId",
                principalTable: "paiements",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // La facture A5 remplace la feuille d'origine, donnée d'office. Les centres qui ont choisi Moderne ou Compact les gardent.
            migrationBuilder.Sql("""UPDATE centres SET "StyleRecu" = 'FactureA5' WHERE "StyleRecu" = 'Classique';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // L'ancienne version de l'application ne connaît pas les factures.
            migrationBuilder.Sql("""UPDATE centres SET "StyleRecu" = 'Classique' WHERE "StyleRecu" IN ('FactureA4', 'FactureA5');""");

            migrationBuilder.DropForeignKey(
                name: "FK_ventes_documents_paiements_PaiementId",
                table: "ventes_documents");

            migrationBuilder.DropIndex(
                name: "IX_ventes_documents_PaiementId",
                table: "ventes_documents");

            migrationBuilder.DropColumn(
                name: "PaiementId",
                table: "ventes_documents");
        }
    }
}
