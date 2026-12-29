using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class ClientsParmiLesApprenants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EstClient",
                table: "apprenants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.DropCheckConstraint(
                name: "CK_ventes_comptoir_acheteur",
                table: "ventes_comptoir");

            // Chaque client déjà enregistré garde son identifiant : ses ventes le retrouvent, et rien n'est perdu.
            migrationBuilder.Sql("""
                INSERT INTO apprenants ("Id", "Nom", "Prenom", "Telephone", "LangueInterface", "SiteId", "CentreId", "EstClient")
                SELECT "Id", "Nom", "Prenom", "Telephone", 'Francais', "SiteId", "CentreId", TRUE FROM clients;
                UPDATE ventes_comptoir SET "ApprenantId" = "ClientId" WHERE "ClientId" IS NOT NULL;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_ventes_comptoir_clients_ClientId",
                table: "ventes_comptoir");

            migrationBuilder.DropTable(
                name: "clients");

            migrationBuilder.DropIndex(
                name: "IX_ventes_comptoir_ClientId",
                table: "ventes_comptoir");

            migrationBuilder.DropColumn(
                name: "ClientId",
                table: "ventes_comptoir");

            migrationBuilder.AlterColumn<Guid>(
                name: "ApprenantId",
                table: "ventes_comptoir",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "ApprenantId",
                table: "ventes_comptoir",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "ClientId",
                table: "ventes_comptoir",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "clients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Prenom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Telephone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_clients_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_clients_sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Seuls ceux qui ne sont toujours que clients retournent dans leur table.
            migrationBuilder.Sql("""
                INSERT INTO clients ("Id", "Nom", "Prenom", "Telephone", "SiteId", "CentreId")
                SELECT "Id", "Nom", "Prenom", "Telephone", "SiteId", "CentreId" FROM apprenants WHERE "EstClient";
                UPDATE ventes_comptoir v SET "ClientId" = v."ApprenantId", "ApprenantId" = NULL
                FROM apprenants a WHERE a."Id" = v."ApprenantId" AND a."EstClient";
                DELETE FROM apprenants WHERE "EstClient";
                """);

            migrationBuilder.DropColumn(
                name: "EstClient",
                table: "apprenants");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_comptoir_ClientId",
                table: "ventes_comptoir",
                column: "ClientId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ventes_comptoir_acheteur",
                table: "ventes_comptoir",
                sql: "(\"ApprenantId\" IS NULL) <> (\"ClientId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_clients_CentreId",
                table: "clients",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_clients_SiteId",
                table: "clients",
                column: "SiteId");

            migrationBuilder.AddForeignKey(
                name: "FK_ventes_comptoir_clients_ClientId",
                table: "ventes_comptoir",
                column: "ClientId",
                principalTable: "clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
