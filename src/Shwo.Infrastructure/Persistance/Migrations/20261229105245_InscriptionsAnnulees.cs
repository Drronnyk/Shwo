using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shwo.Infrastructure.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class InscriptionsAnnulees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "AnnuleeLe",
                table: "inscriptions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotifAnnulation",
                table: "inscriptions",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnnuleeLe",
                table: "inscriptions");

            migrationBuilder.DropColumn(
                name: "MotifAnnulation",
                table: "inscriptions");
        }
    }
}
