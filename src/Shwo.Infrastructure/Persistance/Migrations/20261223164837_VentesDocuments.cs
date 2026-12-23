using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class VentesDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "VenteId",
                table: "documents_mouvements",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ventes_documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Titre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    PrixUnitaire = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    Quantite = table.Column<int>(type: "integer", nullable: false),
                    Montant = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    Mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DateVente = table.Column<DateOnly>(type: "date", nullable: false),
                    EstAnnulee = table.Column<bool>(type: "boolean", nullable: false),
                    MotifAnnulation = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    NumeroRecu = table.Column<long>(type: "bigint", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    InscriptionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ventes_documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ventes_documents_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ventes_documents_documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ventes_documents_inscriptions_InscriptionId",
                        column: x => x.InscriptionId,
                        principalTable: "inscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_documents_mouvements_VenteId",
                table: "documents_mouvements",
                column: "VenteId");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_documents_CentreId",
                table: "ventes_documents",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_documents_CentreId_NumeroRecu",
                table: "ventes_documents",
                columns: new[] { "CentreId", "NumeroRecu" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ventes_documents_DocumentId",
                table: "ventes_documents",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_documents_InscriptionId",
                table: "ventes_documents",
                column: "InscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_ventes_documents_Reference",
                table: "ventes_documents",
                column: "Reference");

            migrationBuilder.AddForeignKey(
                name: "FK_documents_mouvements_ventes_documents_VenteId",
                table: "documents_mouvements",
                column: "VenteId",
                principalTable: "ventes_documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_documents_mouvements_ventes_documents_VenteId",
                table: "documents_mouvements");

            migrationBuilder.DropTable(
                name: "ventes_documents");

            migrationBuilder.DropIndex(
                name: "IX_documents_mouvements_VenteId",
                table: "documents_mouvements");

            migrationBuilder.DropColumn(
                name: "VenteId",
                table: "documents_mouvements");
        }
    }
}
