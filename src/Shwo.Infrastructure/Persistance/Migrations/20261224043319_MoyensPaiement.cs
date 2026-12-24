using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class MoyensPaiement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Les centres déjà ouverts gardent leurs trois moyens et reçoivent le virement : une valeur vide n'en laisserait aucun.
            migrationBuilder.AddColumn<string>(
                name: "ModesPaiement",
                table: "centres",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "Especes,OrangeMoney,MtnMobileMoney,VirementBancaire");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ModesPaiement",
                table: "centres");
        }
    }
}
