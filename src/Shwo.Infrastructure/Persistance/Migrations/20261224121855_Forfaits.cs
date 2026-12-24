using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class Forfaits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "forfaits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    PourQui = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    PrixMensuel = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: true),
                    PrixImport = table.Column<decimal>(type: "numeric(12,0)", precision: 12, scale: 0, nullable: true),
                    Support = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Ordre = table.Column<int>(type: "integer", nullable: false),
                    MisEnAvant = table.Column<bool>(type: "boolean", nullable: false),
                    Publie = table.Column<bool>(type: "boolean", nullable: false),
                    LimiteComptes = table.Column<int>(type: "integer", nullable: true),
                    LimiteEmailsParMois = table.Column<int>(type: "integer", nullable: true),
                    LimiteEmplacements = table.Column<int>(type: "integer", nullable: true),
                    LimiteEtudiants = table.Column<int>(type: "integer", nullable: true),
                    LimiteSmsParMois = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_forfaits", x => x.Id);
                });

            // Les trois forfaits de départ, modifiables ensuite dans l'espace d'administration. SMS : affichés « bientôt ».
            migrationBuilder.InsertData(
                table: "forfaits",
                columns: ["Id", "Nom", "PourQui", "PrixMensuel", "PrixImport", "Support", "Ordre", "MisEnAvant", "Publie",
                    "LimiteEtudiants", "LimiteComptes", "LimiteEmplacements", "LimiteEmailsParMois", "LimiteSmsParMois"],
                values: new object[,]
                {
                    { new Guid("019b5000-0000-7000-8000-000000000001"), "Essentiel", "Pour un centre qui démarre",
                        15000m, 25000m, "Support par e-mail", 1, false, true, 100, 5, 1, 500, 50 },
                    { new Guid("019b5000-0000-7000-8000-000000000002"), "Croissance", "Pour un centre qui se développe",
                        35000m, 50000m, "Support prioritaire", 2, true, true, 400, 15, 3, 2000, 200 },
                    { new Guid("019b5000-0000-7000-8000-000000000003"), "Réseau", "Pour les centres à plusieurs sites",
                        75000m, 0m, "Un interlocuteur dédié", 3, false, true, null, null, null, 5000, 500 },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "forfaits");
        }
    }
}
