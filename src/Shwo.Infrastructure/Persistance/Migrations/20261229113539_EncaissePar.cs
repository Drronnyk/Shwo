using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class EncaissePar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EncaissePar",
                table: "ventes_documents",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EncaissePar",
                table: "paiements",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            // Le journal d'activité sait déjà qui a encaissé les anciennes opérations, reçu par reçu.
            foreach ((string table, string debut) in new[] { ("paiements", "Paiement"), ("ventes_documents", "Vente") })
            {
                migrationBuilder.Sql($"""
                    UPDATE {table} o
                    SET "EncaissePar" = COALESCE(
                        (SELECT NULLIF(TRIM(CONCAT_WS(' ', u."Prenom", u."Nom")), '')
                         FROM utilisateurs u WHERE u."Email" = j."Auteur" AND u."CentreId" = j."CentreId" LIMIT 1),
                        j."Auteur")
                    FROM journal j
                    WHERE j."CentreId" = o."CentreId"
                        AND j."Texte" LIKE '{debut} REC-' || LPAD(o."NumeroRecu"::text, GREATEST(6, LENGTH(o."NumeroRecu"::text)), '0') || ' : %';
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EncaissePar",
                table: "ventes_documents");

            migrationBuilder.DropColumn(
                name: "EncaissePar",
                table: "paiements");
        }
    }
}
