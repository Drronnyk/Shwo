using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class Sessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Examen",
                table: "inscriptions",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SessionId",
                table: "inscriptions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "creneaux",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    HeureDebut = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    HeureFin = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Actif = table.Column<bool>(type: "boolean", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_creneaux", x => x.Id);
                    table.ForeignKey(
                        name: "FK_creneaux_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "examens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Organisme = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LangueId = table.Column<Guid>(type: "uuid", nullable: false),
                    Niveau = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Actif = table.Column<bool>(type: "boolean", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_examens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_examens_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_examens_langues_LangueId",
                        column: x => x.LangueId,
                        principalTable: "langues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LangueId = table.Column<Guid>(type: "uuid", nullable: false),
                    Niveau = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ExamenId = table.Column<Guid>(type: "uuid", nullable: true),
                    DateDebut = table.Column<DateOnly>(type: "date", nullable: false),
                    DateFin = table.Column<DateOnly>(type: "date", nullable: false),
                    Places = table.Column<int>(type: "integer", nullable: true),
                    JoursRetardAdmis = table.Column<int>(type: "integer", nullable: false),
                    Prix = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: true),
                    EnseignantId = table.Column<Guid>(type: "uuid", nullable: true),
                    InscriptionsFermees = table.Column<bool>(type: "boolean", nullable: false),
                    CreneauId = table.Column<Guid>(type: "uuid", nullable: true),
                    Jours = table.Column<string[]>(type: "text[]", nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sessions_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sessions_creneaux_CreneauId",
                        column: x => x.CreneauId,
                        principalTable: "creneaux",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sessions_examens_ExamenId",
                        column: x => x.ExamenId,
                        principalTable: "examens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sessions_langues_LangueId",
                        column: x => x.LangueId,
                        principalTable: "langues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sessions_membres_personnel_EnseignantId",
                        column: x => x.EnseignantId,
                        principalTable: "membres_personnel",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sessions_sites_SiteId",
                        column: x => x.SiteId,
                        principalTable: "sites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_SessionId",
                table: "inscriptions",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_creneaux_CentreId",
                table: "creneaux",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_examens_CentreId",
                table: "examens",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_examens_LangueId",
                table: "examens",
                column: "LangueId");

            migrationBuilder.CreateIndex(
                name: "IX_sessions_CentreId",
                table: "sessions",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_sessions_CreneauId",
                table: "sessions",
                column: "CreneauId");

            migrationBuilder.CreateIndex(
                name: "IX_sessions_EnseignantId",
                table: "sessions",
                column: "EnseignantId");

            migrationBuilder.CreateIndex(
                name: "IX_sessions_ExamenId",
                table: "sessions",
                column: "ExamenId");

            migrationBuilder.CreateIndex(
                name: "IX_sessions_LangueId",
                table: "sessions",
                column: "LangueId");

            migrationBuilder.CreateIndex(
                name: "IX_sessions_SiteId_DateFin",
                table: "sessions",
                columns: new[] { "SiteId", "DateFin" });

            migrationBuilder.AddForeignKey(
                name: "FK_inscriptions_sessions_SessionId",
                table: "inscriptions",
                column: "SessionId",
                principalTable: "sessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_inscriptions_sessions_SessionId",
                table: "inscriptions");

            migrationBuilder.DropTable(
                name: "sessions");

            migrationBuilder.DropTable(
                name: "creneaux");

            migrationBuilder.DropTable(
                name: "examens");

            migrationBuilder.DropIndex(
                name: "IX_inscriptions_SessionId",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "Examen",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "SessionId",
                table: "inscriptions");
        }
    }
}
