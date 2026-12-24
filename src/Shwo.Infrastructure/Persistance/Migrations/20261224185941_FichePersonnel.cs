using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class FichePersonnel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AnneesExperience",
                table: "membres_personnel",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Certifications",
                table: "membres_personnel",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ContratDebut",
                table: "membres_personnel",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ContratFin",
                table: "membres_personnel",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContratType",
                table: "membres_personnel",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateNaissance",
                table: "membres_personnel",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "JoursDisponibles",
                table: "membres_personnel",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<string>(
                name: "LieuNaissance",
                table: "membres_personnel",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Nationalite",
                table: "membres_personnel",
                type: "character varying(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NiveauEtudes",
                table: "membres_personnel",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaieCompteBancaire",
                table: "membres_personnel",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaieMobileMoney",
                table: "membres_personnel",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaieMode",
                table: "membres_personnel",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaieNumeroCnps",
                table: "membres_personnel",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PaieRemuneration",
                table: "membres_personnel",
                type: "numeric(12,0)",
                precision: 12,
                scale: 0,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PieceExpireLe",
                table: "membres_personnel",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PieceNumero",
                table: "membres_personnel",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PieceType",
                table: "membres_personnel",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Quartier",
                table: "membres_personnel",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Sexe",
                table: "membres_personnel",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UrgenceLien",
                table: "membres_personnel",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UrgenceNom",
                table: "membres_personnel",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UrgenceTelephone",
                table: "membres_personnel",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ville",
                table: "membres_personnel",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnneesExperience",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "Certifications",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "ContratDebut",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "ContratFin",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "ContratType",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "DateNaissance",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "JoursDisponibles",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "LieuNaissance",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "Nationalite",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "NiveauEtudes",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PaieCompteBancaire",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PaieMobileMoney",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PaieMode",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PaieNumeroCnps",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PaieRemuneration",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PieceExpireLe",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PieceNumero",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "PieceType",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "Quartier",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "Sexe",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "UrgenceLien",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "UrgenceNom",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "UrgenceTelephone",
                table: "membres_personnel");

            migrationBuilder.DropColumn(
                name: "Ville",
                table: "membres_personnel");
        }
    }
}
