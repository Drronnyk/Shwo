using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class ParametrageLangues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Les frais d'inscription quittent les tarifs pour les paramètres du centre.
            //    On garde le plus élevé des frais existants : personne ne paie moins que prévu par surprise.
            migrationBuilder.CreateTable(
                name: "parametres_centre",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FraisInscription = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parametres_centre", x => x.Id);
                });

            migrationBuilder.Sql("""
                INSERT INTO parametres_centre ("Id", "FraisInscription")
                SELECT gen_random_uuid(), COALESCE(MAX("FraisInscription"), 0) FROM tarifs;
                """);

            // 2. Les informations de la langue. Les langues existantes reçoivent le drapeau de leur pays,
            //    le violet de Shwo, 3 échéances, et sont ouvertes sur tous les sites (comme avant).
            migrationBuilder.AddColumn<string>(
                name: "Couleur",
                table: "langues",
                type: "character(7)",
                fixedLength: true,
                maxLength: 7,
                nullable: false,
                defaultValue: "#6439d2");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "langues",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Drapeau",
                table: "langues",
                type: "character(2)",
                fixedLength: true,
                maxLength: 2,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "NombreEcheances",
                table: "langues",
                type: "integer",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<Guid[]>(
                name: "SitesActifs",
                table: "langues",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.Sql("""
                UPDATE langues SET "Drapeau" = CASE "Code"
                    WHEN 'en' THEN 'gb' WHEN 'ar' THEN 'sa' WHEN 'zh' THEN 'cn' WHEN 'ja' THEN 'jp'
                    WHEN 'ko' THEN 'kr' WHEN 'sw' THEN 'tz' WHEN 'el' THEN 'gr' WHEN 'he' THEN 'il'
                    WHEN 'hi' THEN 'in' WHEN 'fa' THEN 'ir' WHEN 'uk' THEN 'ua' WHEN 'vi' THEN 'vn'
                    WHEN 'da' THEN 'dk' WHEN 'sv' THEN 'se' WHEN 'cs' THEN 'cz'
                    ELSE "Code" END;
                UPDATE langues SET "SitesActifs" = COALESCE((SELECT array_agg("Id") FROM sites), '{}');
                """);

            // 3. Les niveaux proposés : ceux qui avaient un tarif, 12 semaines chacun en attendant mieux.
            migrationBuilder.CreateTable(
                name: "langues_niveaux",
                columns: table => new
                {
                    Niveau = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LangueId = table.Column<Guid>(type: "uuid", nullable: false),
                    DureeSemaines = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_langues_niveaux", x => new { x.LangueId, x.Niveau });
                    table.ForeignKey(
                        name: "FK_langues_niveaux_langues_LangueId",
                        column: x => x.LangueId,
                        principalTable: "langues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO langues_niveaux ("LangueId", "Niveau", "DureeSemaines")
                SELECT DISTINCT "LangueId", "Niveau", 12 FROM tarifs;
                """);

            // 4. Le prix dépend maintenant du site : chaque ancien tarif est recopié sur chaque site, au même prix.
            migrationBuilder.DropIndex(
                name: "IX_tarifs_LangueId_Niveau",
                table: "tarifs");

            migrationBuilder.AddColumn<Guid>(
                name: "SiteId",
                table: "tarifs",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                INSERT INTO tarifs ("Id", "LangueId", "Niveau", "Mensualite", "FraisInscription", "SiteId")
                SELECT gen_random_uuid(), t."LangueId", t."Niveau", t."Mensualite", t."FraisInscription", s."Id"
                FROM tarifs t CROSS JOIN sites s
                WHERE t."SiteId" IS NULL;
                DELETE FROM tarifs WHERE "SiteId" IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "SiteId",
                table: "tarifs",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "FraisInscription",
                table: "tarifs");

            migrationBuilder.CreateIndex(
                name: "IX_tarifs_LangueId_Niveau_SiteId",
                table: "tarifs",
                columns: new[] { "LangueId", "Niveau", "SiteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tarifs_SiteId",
                table: "tarifs",
                column: "SiteId");

            migrationBuilder.AddForeignKey(
                name: "FK_tarifs_sites_SiteId",
                table: "tarifs",
                column: "SiteId",
                principalTable: "sites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 5. Le nombre de mensualités d'une inscription. Null pour les inscriptions déjà faites :
            //    leurs mensualités continuent jusqu'à la fin des cours, comme avant.
            migrationBuilder.AddColumn<int>(
                name: "NombreEcheances",
                table: "inscriptions",
                type: "integer",
                nullable: true);

            // 6. Les niveaux que prend chaque enseignant. Aucun au départ : tous les niveaux.
            migrationBuilder.CreateTable(
                name: "membres_personnel_niveaux",
                columns: table => new
                {
                    LangueId = table.Column<Guid>(type: "uuid", nullable: false),
                    Niveau = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MembrePersonnelId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membres_personnel_niveaux", x => new { x.MembrePersonnelId, x.LangueId, x.Niveau });
                    table.ForeignKey(
                        name: "FK_membres_personnel_niveaux_membres_personnel_MembrePersonnel~",
                        column: x => x.MembrePersonnelId,
                        principalTable: "membres_personnel",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tarifs_sites_SiteId",
                table: "tarifs");

            migrationBuilder.DropTable(
                name: "langues_niveaux");

            migrationBuilder.DropTable(
                name: "membres_personnel_niveaux");

            migrationBuilder.DropTable(
                name: "parametres_centre");

            migrationBuilder.DropIndex(
                name: "IX_tarifs_LangueId_Niveau_SiteId",
                table: "tarifs");

            migrationBuilder.DropIndex(
                name: "IX_tarifs_SiteId",
                table: "tarifs");

            migrationBuilder.DropColumn(
                name: "SiteId",
                table: "tarifs");

            migrationBuilder.DropColumn(
                name: "Couleur",
                table: "langues");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "langues");

            migrationBuilder.DropColumn(
                name: "Drapeau",
                table: "langues");

            migrationBuilder.DropColumn(
                name: "NombreEcheances",
                table: "langues");

            migrationBuilder.DropColumn(
                name: "SitesActifs",
                table: "langues");

            migrationBuilder.DropColumn(
                name: "NombreEcheances",
                table: "inscriptions");

            migrationBuilder.AddColumn<decimal>(
                name: "FraisInscription",
                table: "tarifs",
                type: "numeric(12,0)",
                precision: 12,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_tarifs_LangueId_Niveau",
                table: "tarifs",
                columns: new[] { "LangueId", "Niveau" },
                unique: true);
        }
    }
}
