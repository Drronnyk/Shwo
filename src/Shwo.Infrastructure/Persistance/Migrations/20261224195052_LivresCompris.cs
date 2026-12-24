using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class LivresCompris : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid[]>(
                name: "LivresCompris",
                table: "langues_niveaux",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.AddColumn<Guid>(
                name: "LivreComprisId",
                table: "documents_mouvements",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "inscriptions_livres",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Titre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    RemisLe = table.Column<DateOnly>(type: "date", nullable: true),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    InscriptionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inscriptions_livres", x => x.Id);
                    table.ForeignKey(
                        name: "FK_inscriptions_livres_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscriptions_livres_documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscriptions_livres_inscriptions_InscriptionId",
                        column: x => x.InscriptionId,
                        principalTable: "inscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_documents_mouvements_LivreComprisId",
                table: "documents_mouvements",
                column: "LivreComprisId");

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_livres_CentreId",
                table: "inscriptions_livres",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_livres_DocumentId",
                table: "inscriptions_livres",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_livres_InscriptionId_DocumentId",
                table: "inscriptions_livres",
                columns: new[] { "InscriptionId", "DocumentId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_documents_mouvements_inscriptions_livres_LivreComprisId",
                table: "documents_mouvements",
                column: "LivreComprisId",
                principalTable: "inscriptions_livres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_documents_mouvements_inscriptions_livres_LivreComprisId",
                table: "documents_mouvements");

            migrationBuilder.DropTable(
                name: "inscriptions_livres");

            migrationBuilder.DropIndex(
                name: "IX_documents_mouvements_LivreComprisId",
                table: "documents_mouvements");

            migrationBuilder.DropColumn(
                name: "LivresCompris",
                table: "langues_niveaux");

            migrationBuilder.DropColumn(
                name: "LivreComprisId",
                table: "documents_mouvements");
        }
    }
}
