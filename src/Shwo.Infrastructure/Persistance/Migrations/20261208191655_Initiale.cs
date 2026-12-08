using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class Initiale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "langues",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Code = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_langues", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Ville = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sites", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tarifs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LangueId = table.Column<Guid>(type: "uuid", nullable: false),
                    Niveau = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Mensualite = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    FraisInscription = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tarifs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tarifs_langues_LangueId",
                        column: x => x.LangueId,
                        principalTable: "langues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "apprenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Prenom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Telephone = table.Column<string>(type: "character varying(13)", maxLength: 13, nullable: false),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    LangueInterface = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_apprenants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_apprenants_sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ApprenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    LangueId = table.Column<Guid>(type: "uuid", nullable: false),
                    Niveau = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    DateDebut = table.Column<DateOnly>(type: "date", nullable: false),
                    DateFin = table.Column<DateOnly>(type: "date", nullable: true),
                    Statut = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Mensualite = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    FraisInscription = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    DateAncrage = table.Column<DateOnly>(type: "date", nullable: false),
                    MoisFacturesDepuisAncrage = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_inscriptions_apprenants_ApprenantId",
                        column: x => x.ApprenantId,
                        principalTable: "apprenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscriptions_langues_LangueId",
                        column: x => x.LangueId,
                        principalTable: "langues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inscriptions_sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "echeances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Numero = table.Column<int>(type: "integer", nullable: false),
                    DateEcheance = table.Column<DateOnly>(type: "date", nullable: false),
                    MontantDu = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    InscriptionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_echeances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_echeances_inscriptions_InscriptionId",
                        column: x => x.InscriptionId,
                        principalTable: "inscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "paiements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Montant = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false),
                    Mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    DatePaiement = table.Column<DateOnly>(type: "date", nullable: false),
                    EstAnnule = table.Column<bool>(type: "boolean", nullable: false),
                    MotifAnnulation = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    InscriptionId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_paiements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_paiements_inscriptions_InscriptionId",
                        column: x => x.InscriptionId,
                        principalTable: "inscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_apprenants_Nom_Prenom",
                table: "apprenants",
                columns: new[] { "Nom", "Prenom" });

            migrationBuilder.CreateIndex(
                name: "IX_apprenants_SiteId",
                table: "apprenants",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_apprenants_Telephone",
                table: "apprenants",
                column: "Telephone");

            migrationBuilder.CreateIndex(
                name: "IX_echeances_InscriptionId_Type_Numero",
                table: "echeances",
                columns: new[] { "InscriptionId", "Type", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_ApprenantId",
                table: "inscriptions",
                column: "ApprenantId");

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_LangueId",
                table: "inscriptions",
                column: "LangueId");

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_SiteId_Statut",
                table: "inscriptions",
                columns: new[] { "SiteId", "Statut" });

            migrationBuilder.CreateIndex(
                name: "IX_langues_Code",
                table: "langues",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_paiements_InscriptionId",
                table: "paiements",
                column: "InscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_paiements_Reference",
                table: "paiements",
                column: "Reference");

            migrationBuilder.CreateIndex(
                name: "IX_tarifs_LangueId_Niveau",
                table: "tarifs",
                columns: new[] { "LangueId", "Niveau" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "echeances");

            migrationBuilder.DropTable(
                name: "paiements");

            migrationBuilder.DropTable(
                name: "tarifs");

            migrationBuilder.DropTable(
                name: "inscriptions");

            migrationBuilder.DropTable(
                name: "apprenants");

            migrationBuilder.DropTable(
                name: "langues");

            migrationBuilder.DropTable(
                name: "sites");
        }
    }
}
