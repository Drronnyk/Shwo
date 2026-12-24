using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class Photos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PhotoModifieeLe",
                table: "membres_personnel",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PhotoModifieeLe",
                table: "examens",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PhotoModifieeLe",
                table: "documents",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PhotoModifieeLe",
                table: "apprenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "photos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SujetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Contenu = table.Column<byte[]>(type: "bytea", nullable: false),
                    TypeMime = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CentreId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_photos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_photos_centres_CentreId",
                        column: x => x.CentreId,
                        principalTable: "centres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_photos_CentreId",
                table: "photos",
                column: "CentreId");

            migrationBuilder.CreateIndex(
                name: "IX_photos_SujetId",
                table: "photos",
                column: "SujetId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "photos");

            migrationBuilder.DropColumn(
                name: "PhotoModifieeLe",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PhotoModifieeLe",
                table: "examens");

            migrationBuilder.DropColumn(
                name: "PhotoModifieeLe",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "PhotoModifieeLe",
                table: "apprenants");
        }
    }
}
