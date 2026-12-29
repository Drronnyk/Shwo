using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class AvanceReportee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AvanceRecue",
                table: "inscriptions",
                type: "numeric(12,0)",
                precision: 12,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "AvanceReportee",
                table: "inscriptions",
                type: "numeric(12,0)",
                precision: 12,
                scale: 0,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "PrecedenteId",
                table: "inscriptions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_inscriptions_PrecedenteId",
                table: "inscriptions",
                column: "PrecedenteId");

            migrationBuilder.AddForeignKey(
                name: "FK_inscriptions_inscriptions_PrecedenteId",
                table: "inscriptions",
                column: "PrecedenteId",
                principalTable: "inscriptions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_inscriptions_inscriptions_PrecedenteId",
                table: "inscriptions");

            migrationBuilder.DropIndex(
                name: "IX_inscriptions_PrecedenteId",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "AvanceRecue",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "AvanceReportee",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "PrecedenteId",
                table: "inscriptions");
        }
    }
}
