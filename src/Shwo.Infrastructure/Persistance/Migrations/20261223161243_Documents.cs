using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class Documents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Titre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    LangueId = table.Column<Guid>(type: "uuid", nullable: true),
                    Niveau = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Prix = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    Actif = table.Column<bool>(type: "boolean", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_documents_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_documents_langues_LangueId",
                        column: x => x.LangueId,
                        principalTable: "langues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "documents_mouvements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Quantite = table.Column<int>(type: "integer", nullable: false),
                    Le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    StockApres = table.Column<int>(type: "integer", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documents_mouvements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_documents_mouvements_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_documents_mouvements_documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_documents_mouvements_sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "documents_stocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantite = table.Column<int>(type: "integer", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documents_stocks", x => x.Id);
                    table.CheckConstraint("CK_documents_stocks_quantite", "\"Quantite\" >= 0");
                    table.ForeignKey(
                        name: "FK_documents_stocks_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_documents_stocks_documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_documents_stocks_sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_documents_CentreId",
                table: "documents",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_documents_LangueId",
                table: "documents",
                column: "LangueId");

            migrationBuilder.CreateIndex(
                name: "IX_documents_mouvements_CentreId",
                table: "documents_mouvements",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_documents_mouvements_DocumentId_SiteId_Le",
                table: "documents_mouvements",
                columns: new[] { "DocumentId", "SiteId", "Le" });

            migrationBuilder.CreateIndex(
                name: "IX_documents_mouvements_SiteId",
                table: "documents_mouvements",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_documents_stocks_CentreId",
                table: "documents_stocks",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_documents_stocks_DocumentId_SiteId",
                table: "documents_stocks",
                columns: new[] { "DocumentId", "SiteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_documents_stocks_SiteId",
                table: "documents_stocks",
                column: "SiteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "documents_mouvements");

            migrationBuilder.DropTable(
                name: "documents_stocks");

            migrationBuilder.DropTable(
                name: "documents");
        }
    }
}
