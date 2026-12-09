using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class ComptesActifs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Les comptes qui existent déjà restent actifs : defaultValue vaut true, et non false comme proposé par EF.
            // Le modèle, lui, n'a pas de valeur par défaut : c'est le code (Utilisateur.Actif = true) qui la donne.
            migrationBuilder.AddColumn<bool>(
                name: "Actif",
                table: "utilisateurs",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Actif",
                table: "utilisateurs");
        }
    }
}
