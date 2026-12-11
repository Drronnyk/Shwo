using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class PrixParNiveau : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// Passage au prix par niveau : les données existantes sont converties avant que les anciennes colonnes disparaissent.
        /// <list type="bullet">
        /// <item>Tarif : prix du niveau = mensualité × nombre d'échéances de la langue.</item>
        /// <item>Langue : frais d'inscription = ceux du centre, qui disparaissent.</item>
        /// <item>Inscription : prix = mensualité × nombre de mensualités prévues (ou déjà facturées) ;
        /// fin du niveau = début + durée du niveau (12 semaines si la langue ne le propose plus).
        /// Une inscription non terminée reçoit une échéance « prix du niveau » pour ce qui n'a pas encore été facturé.</item>
        /// </list>
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Prix",
                table: "tarifs",
                type: "numeric(12,0)",
                precision: 12,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FraisInscription",
                table: "langues",
                type: "numeric(12,0)",
                precision: 12,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Prix",
                table: "inscriptions",
                type: "numeric(12,0)",
                precision: 12,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateFinNiveau",
                table: "inscriptions",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.Sql("""
                UPDATE tarifs AS t
                SET "Prix" = t."Mensualite" * l."NombreEcheances"
                FROM langues AS l
                WHERE l."Id" = t."LangueId";

                UPDATE langues
                SET "FraisInscription" = COALESCE((SELECT p."FraisInscription" FROM parametres_centre AS p LIMIT 1), 0);

                UPDATE inscriptions AS i
                SET "Prix" = i."Mensualite" * COALESCE(i."NombreEcheances", GREATEST(i."MoisFacturesDepuisAncrage", 1)),
                    "DateFinNiveau" = i."DateDebut" + 7 * COALESCE(
                        (SELECT n."DureeSemaines" FROM langues_niveaux AS n
                         WHERE n."LangueId" = i."LangueId" AND n."Niveau" = i."Niveau"),
                        12);

                INSERT INTO echeances ("Id", "InscriptionId", "Type", "Numero", "DateEcheance", "MontantDu")
                SELECT gen_random_uuid(), i."Id", 'PrixNiveau', 0, i."DateFinNiveau",
                       i."Prix" - COALESCE(SUM(e."MontantDu") FILTER (WHERE e."Type" = 'Mensualite'), 0)
                FROM inscriptions AS i
                LEFT JOIN echeances AS e ON e."InscriptionId" = i."Id"
                WHERE i."Statut" <> 'Terminee'
                GROUP BY i."Id", i."DateFinNiveau", i."Prix"
                HAVING i."Prix" - COALESCE(SUM(e."MontantDu") FILTER (WHERE e."Type" = 'Mensualite'), 0) > 0;
                """);

            migrationBuilder.DropTable(
                name: "parametres_centre");

            migrationBuilder.DropColumn(
                name: "Mensualite",
                table: "tarifs");

            migrationBuilder.DropColumn(
                name: "NombreEcheances",
                table: "langues");

            migrationBuilder.DropColumn(
                name: "Mensualite",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "MoisFacturesDepuisAncrage",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "NombreEcheances",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "DateAncrage",
                table: "inscriptions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Prix",
                table: "tarifs");

            migrationBuilder.DropColumn(
                name: "FraisInscription",
                table: "langues");

            migrationBuilder.DropColumn(
                name: "Prix",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "DateFinNiveau",
                table: "inscriptions");

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateAncrage",
                table: "inscriptions",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<decimal>(
                name: "Mensualite",
                table: "tarifs",
                type: "numeric(12,0)",
                precision: 12,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "NombreEcheances",
                table: "langues",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "Mensualite",
                table: "inscriptions",
                type: "numeric(12,0)",
                precision: 12,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "MoisFacturesDepuisAncrage",
                table: "inscriptions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "NombreEcheances",
                table: "inscriptions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "parametres_centre",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FraisInscription = table.Column<decimal>(type: "numeric(12,0)", precision: 12, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parametres_centre", x => x.Id);
                });
        }
    }
}
