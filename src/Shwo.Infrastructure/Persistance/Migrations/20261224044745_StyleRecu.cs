using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class StyleRecu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Les centres déjà ouverts gardent la feuille qu'ils connaissent.
            migrationBuilder.AddColumn<string>(
                name: "StyleRecu",
                table: "centres",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Classique");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StyleRecu",
                table: "centres");
        }
    }
}
