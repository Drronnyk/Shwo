using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class ProfilApprenants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "DateNaissance",
                table: "apprenants",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LieuNaissance",
                table: "apprenants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nationalite",
                table: "apprenants",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NiveauEtudes",
                table: "apprenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Objectif",
                table: "apprenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PieceExpireLe",
                table: "apprenants",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PieceNumero",
                table: "apprenants",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PieceType",
                table: "apprenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Profession",
                table: "apprenants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Quartier",
                table: "apprenants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsableFiliation",
                table: "apprenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsableNom",
                table: "apprenants",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponsableTelephone",
                table: "apprenants",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Sexe",
                table: "apprenants",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ville",
                table: "apprenants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateNaissance",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "LieuNaissance",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "Nationalite",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "NiveauEtudes",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "Objectif",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "PieceExpireLe",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "PieceNumero",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "PieceType",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "Profession",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "Quartier",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "ResponsableFiliation",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "ResponsableNom",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "ResponsableTelephone",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "Sexe",
                table: "apprenants");

            migrationBuilder.DropColumn(
                name: "Ville",
                table: "apprenants");
        }
    }
}
