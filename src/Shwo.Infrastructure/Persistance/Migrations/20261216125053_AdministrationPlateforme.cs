using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <summary>
    /// J18 : l'administrateur de la plateforme et les adresses e-mail uniques.
    /// - Un drapeau EstAdministrateurPlateforme sur les comptes, posé sur le premier directeur du centre historique.
    /// - Un index unique partiel sur l'e-mail des apprenants et du personnel. Avant de le créer, la migration
    ///   cherche les adresses en double : s'il y en a, elle échoue en les listant, pour qu'on les corrige à la main.
    /// </summary>
    public partial class AdministrationPlateforme : Migration
    {
        /// <summary>Le centre « BingDeutsch », créé par la migration RattacherAuxCentres pour les données d'avant les centres.</summary>
        private const string CentreHistorique = "019b2500-0000-7000-8000-000000000001";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EstAdministrateurPlateforme",
                table: "utilisateurs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Le plus ancien directeur du centre historique : les Id sont des UUID v7, rangés dans l'ordre de création.
            // Une base neuve n'a encore aucun compte : rien à faire, le premier directeur recevra le drapeau à sa création.
            migrationBuilder.Sql($"""
                UPDATE utilisateurs SET "EstAdministrateurPlateforme" = true
                WHERE "Id" = (
                    SELECT u."Id"
                    FROM utilisateurs u
                    JOIN utilisateurs_roles ur ON ur."UserId" = u."Id"
                    JOIN roles r ON r."Id" = ur."RoleId"
                    WHERE r."Name" = 'Directeur' AND u."CentreId" = '{CentreHistorique}'
                    ORDER BY u."Id"
                    LIMIT 1);
                """);

            // Pas d'index sur des données qui le violeraient : on dit lesquelles, au lieu d'une erreur PostgreSQL obscure.
            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    apprenants_en_double text;
                    personnel_en_double text;
                BEGIN
                    SELECT string_agg(adresse, ', ' ORDER BY adresse) INTO apprenants_en_double
                    FROM (SELECT "Email" AS adresse FROM apprenants WHERE "Email" IS NOT NULL
                          GROUP BY "Email" HAVING count(*) > 1) doublons;

                    SELECT string_agg(adresse, ', ' ORDER BY adresse) INTO personnel_en_double
                    FROM (SELECT "Email" AS adresse FROM membres_personnel WHERE "Email" IS NOT NULL
                          GROUP BY "Email" HAVING count(*) > 1) doublons;

                    IF apprenants_en_double IS NOT NULL OR personnel_en_double IS NOT NULL THEN
                        RAISE EXCEPTION 'Migration AdministrationPlateforme impossible : des adresses e-mail sont en double. Corrigez-les puis relancez la migration. apprenants : %. membres_personnel : %.',
                            coalesce(apprenants_en_double, 'aucune'), coalesce(personnel_en_double, 'aucune');
                    END IF;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_membres_personnel_Email",
                table: "membres_personnel",
                column: "Email",
                unique: true,
                filter: "\"Email\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_apprenants_Email",
                table: "apprenants",
                column: "Email",
                unique: true,
                filter: "\"Email\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_membres_personnel_Email",
                table: "membres_personnel");

            migrationBuilder.DropIndex(
                name: "IX_apprenants_Email",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "EstAdministrateurPlateforme",
                table: "utilisateurs");
        }
    }
}
