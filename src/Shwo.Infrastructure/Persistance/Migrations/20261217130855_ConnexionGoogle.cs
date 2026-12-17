using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class ConnexionGoogle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GoogleSujet",
                table: "utilisateurs",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_GoogleSujet",
                table: "utilisateurs",
                column: "GoogleSujet",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_GoogleSujet",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "GoogleSujet",
                table: "utilisateurs");
        }
    }
}
