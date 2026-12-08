using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class NumeroRecu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "numeros_recus");

            migrationBuilder.AddColumn<long>(
                name: "NumeroRecu",
                table: "paiements",
                type: "bigint",
                nullable: false,
                defaultValueSql: "nextval('numeros_recus')");

            migrationBuilder.CreateIndex(
                name: "IX_paiements_NumeroRecu",
                table: "paiements",
                column: "NumeroRecu",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_paiements_NumeroRecu",
                table: "paiements");

            migrationBuilder.DropColumn(
                name: "NumeroRecu",
                table: "paiements");

            migrationBuilder.DropSequence(
                name: "numeros_recus");
        }
    }
}
