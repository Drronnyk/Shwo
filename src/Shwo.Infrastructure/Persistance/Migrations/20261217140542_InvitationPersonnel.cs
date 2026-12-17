using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class InvitationPersonnel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InvitationEmpreinte",
                table: "utilisateurs",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InvitationEnvoyeeLe",
                table: "utilisateurs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "InvitationExpireLe",
                table: "utilisateurs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MembrePersonnelId",
                table: "utilisateurs",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_InvitationEmpreinte",
                table: "utilisateurs",
                column: "InvitationEmpreinte",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_MembrePersonnelId",
                table: "utilisateurs",
                column: "MembrePersonnelId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_utilisateurs_membres_personnel_MembrePersonnelId",
                table: "utilisateurs",
                column: "MembrePersonnelId",
                principalTable: "membres_personnel",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_utilisateurs_membres_personnel_MembrePersonnelId",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_InvitationEmpreinte",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_MembrePersonnelId",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "InvitationEmpreinte",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "InvitationEnvoyeeLe",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "InvitationExpireLe",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "MembrePersonnelId",
                table: "utilisateurs");
        }
    }
}
