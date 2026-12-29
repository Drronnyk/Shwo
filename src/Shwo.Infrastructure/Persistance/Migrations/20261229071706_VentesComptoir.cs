using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class VentesComptoir : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "InscriptionId",
                table: "ventes_documents",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "VenteComptoirId",
                table: "ventes_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "clients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Prenom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Telephone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false)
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

            migrationBuilder.CreateTable(
                name: "ventes_comptoir",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApprenantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClientId = table.Column<Guid>(type: "uuid", nullable: true),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ventes_comptoir", x => x.Id);
                    table.CheckConstraint("CK_ventes_comptoir_acheteur", "(\"ApprenantId\" IS NULL) <> (\"ClientId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_ventes_comptoir_apprenants_ApprenantId",
                        column: x => x.ApprenantId,
                        principalTable: "apprenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ventes_comptoir_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ventes_comptoir_clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ventes_comptoir_sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ventes_documents_VenteComptoirId",
                table: "ventes_documents",
                column: "VenteComptoirId",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ventes_documents_origine",
                table: "ventes_documents",
                sql: "(\"InscriptionId\" IS NULL) <> (\"VenteComptoirId\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_clients_CentreId",
                table: "clients",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_clients_SiteId",
                table: "clients",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_comptoir_ApprenantId",
                table: "ventes_comptoir",
                column: "ApprenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_comptoir_CentreId",
                table: "ventes_comptoir",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_comptoir_ClientId",
                table: "ventes_comptoir",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_comptoir_SiteId",
                table: "ventes_comptoir",
                column: "SiteId");

            migrationBuilder.AddForeignKey(
                name: "FK_ventes_documents_ventes_comptoir_VenteComptoirId",
                table: "ventes_documents",
                column: "VenteComptoirId",
                principalTable: "ventes_comptoir",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ventes_documents_ventes_comptoir_VenteComptoirId",
                table: "ventes_documents");

            migrationBuilder.DropTable(
                name: "ventes_comptoir");

            migrationBuilder.DropTable(
                name: "clients");

            migrationBuilder.DropIndex(
                name: "IX_ventes_documents_VenteComptoirId",
                table: "ventes_documents");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ventes_documents_origine",
                table: "ventes_documents");

            migrationBuilder.DropColumn(
                name: "VenteComptoirId",
                table: "ventes_documents");

            migrationBuilder.AlterColumn<Guid>(
                name: "InscriptionId",
                table: "ventes_documents",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
