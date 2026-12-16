using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class ParametresCentreEtRecus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_paiements_NumeroRecu",
                table: "paiements");

            // La colonne cesse d'abord de puiser dans la séquence, qu'on peut alors supprimer.
            migrationBuilder.AlterColumn<long>(
                name: "NumeroRecu",
                table: "paiements",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValueSql: "nextval('numeros_recus')");

            migrationBuilder.DropSequence(
                name: "numeros_recus");

            migrationBuilder.AddColumn<long>(
                name: "DernierNumeroRecu",
                table: "centres",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            // Les reçus déjà émis gardent leur numéro : chaque centre reprend après son plus grand numéro.
            migrationBuilder.Sql("""
                UPDATE centres c
                SET "DernierNumeroRecu" = COALESCE((SELECT MAX(p."NumeroRecu") FROM paiements p WHERE p."CentreId" = c."Id"), 0);
                """);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LogoModifieLe",
                table: "centres",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "centres_logos",
                columns: table => new
                {
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    Contenu = table.Column<byte[]>(type: "bytea", nullable: false),
                    TypeMime = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_centres_logos", x => x.CentreId);
                    table.ForeignKey(
                        name: "FK_centres_logos_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_paiements_CentreId_NumeroRecu",
                table: "paiements",
                columns: new[] { "CentreId", "NumeroRecu" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "centres_logos");

            migrationBuilder.DropIndex(
                name: "IX_paiements_CentreId_NumeroRecu",
                table: "paiements");

            migrationBuilder.DropColumn(
                name: "DernierNumeroRecu",
                table: "centres");

            migrationBuilder.DropColumn(
                name: "LogoModifieLe",
                table: "centres");

            migrationBuilder.CreateSequence(
                name: "numeros_recus");

            migrationBuilder.AlterColumn<long>(
                name: "NumeroRecu",
                table: "paiements",
                type: "bigint",
                nullable: false,
                defaultValueSql: "nextval('numeros_recus')",
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.CreateIndex(
                name: "IX_paiements_NumeroRecu",
                table: "paiements",
                column: "NumeroRecu",
                unique: true);
        }
    }
}
