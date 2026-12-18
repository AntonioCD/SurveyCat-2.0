using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveyCat.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddSubsanacionCcToFichaObservacionCC : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FechaSubsanacion",
                table: "FichasObservacionesCC",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotaSubsanacion",
                table: "FichasObservacionesCC",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubsanadaPorId",
                table: "FichasObservacionesCC",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FechaSubsanacion",
                table: "FichasObservacionesCC");

            migrationBuilder.DropColumn(
                name: "NotaSubsanacion",
                table: "FichasObservacionesCC");

            migrationBuilder.DropColumn(
                name: "SubsanadaPorId",
                table: "FichasObservacionesCC");
        }
    }
}
