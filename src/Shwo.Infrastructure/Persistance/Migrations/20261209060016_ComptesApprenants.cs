using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class ComptesApprenants : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ApprenantId",
                table: "utilisateurs",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_utilisateurs_ApprenantId",
                table: "utilisateurs",
                column: "ApprenantId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_utilisateurs_apprenants_ApprenantId",
                table: "utilisateurs",
                column: "ApprenantId",
                principalTable: "apprenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_utilisateurs_apprenants_ApprenantId",
                table: "utilisateurs");

            migrationBuilder.DropIndex(
                name: "IX_utilisateurs_ApprenantId",
                table: "utilisateurs");

            migrationBuilder.DropColumn(
                name: "ApprenantId",
                table: "utilisateurs");
        }
    }
}
