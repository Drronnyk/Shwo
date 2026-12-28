using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class EmailsParCentre : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_CentreId",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_GoogleSujet",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_membres_personnel_Email",
                table: "membres_personnel");

            migrationBuilder.DropIndex(
                name: "IX_apprenants_Email",
                table: "apprenants");

            migrationBuilder.AddColumn<string>(
                name: "TamponDerniereConnexion",
                table: "utilisateurs",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_CentreId_NormalizedEmail",
                table: "utilisateurs",
                columns: new[] { "CentreId", "NormalizedEmail" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_GoogleSujet_CentreId",
                table: "utilisateurs",
                columns: new[] { "GoogleSujet", "CentreId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_membres_personnel_CentreId_Email",
                table: "membres_personnel",
                columns: new[] { "CentreId", "Email" },
                unique: true,
                filter: "\"Email\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_apprenants_CentreId_Email",
                table: "apprenants",
                columns: new[] { "CentreId", "Email" },
                unique: true,
                filter: "\"Email\" IS NOT NULL");

            // L'identifiant d'Identity est unique sur toute la base : il devient l'Id du compte, à la place de l'adresse.
            migrationBuilder.Sql("""
                UPDATE utilisateurs SET "UserName" = "Id"::text, "NormalizedUserName" = upper("Id"::text);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Échoue, sans rien perdre, si une adresse sert déjà dans deux centres.
            migrationBuilder.Sql("""
                UPDATE utilisateurs SET "UserName" = "Email", "NormalizedUserName" = "NormalizedEmail";
                """);

            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_CentreId_NormalizedEmail",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_GoogleSujet_CentreId",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_membres_personnel_CentreId_Email",
                table: "membres_personnel");

            migrationBuilder.DropIndex(
                name: "IX_apprenants_CentreId_Email",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "TamponDerniereConnexion",
                table: "utilisateurs");

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_CentreId",
                table: "utilisateurs",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_GoogleSujet",
                table: "utilisateurs",
                column: "GoogleSujet",
                unique: true);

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
    }
}
