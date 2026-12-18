using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveyCat.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddControlCalidadFichas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AsignadoPorId",
                table: "Fichas",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaAsignacionCC",
                table: "Fichas",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaUltimaRevisionCC",
                table: "Fichas",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TecnicoControlCalidadId",
                table: "Fichas",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FichasControlCalidad",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FichaId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroRonda = table.Column<int>(type: "int", nullable: false),
                    TecnicoCCId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Resultado = table.Column<int>(type: "int", nullable: false),
                    ObservacionGeneral = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FechaRevision = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FichasControlCalidad", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FichasControlCalidad_AspNetUsers_TecnicoCCId",
                        column: x => x.TecnicoCCId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FichasControlCalidad_Fichas_FichaId",
                        column: x => x.FichaId,
                        principalTable: "Fichas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FichasObservacionesCC",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FichaId = table.Column<long>(type: "bigint", nullable: false),
                    FichaControlCalidadId = table.Column<long>(type: "bigint", nullable: true),
                    Seccion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Campo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Resuelta = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaResolucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResueltaPorId = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FichasObservacionesCC", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FichasObservacionesCC_FichasControlCalidad_FichaControlCalidadId",
                        column: x => x.FichaControlCalidadId,
                        principalTable: "FichasControlCalidad",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FichasObservacionesCC_Fichas_FichaId",
                        column: x => x.FichaId,
                        principalTable: "Fichas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Fichas_AsignadoPorId",
                table: "Fichas",
                column: "AsignadoPorId");

            migrationBuilder.CreateIndex(
                name: "IX_Fichas_TecnicoControlCalidadId",
                table: "Fichas",
                column: "TecnicoControlCalidadId");

            migrationBuilder.CreateIndex(
                name: "IX_Fichas_TecnicoControlCalidadId_JornadaId",
                table: "Fichas",
                columns: new[] { "TecnicoControlCalidadId", "JornadaId" });

            migrationBuilder.CreateIndex(
                name: "IX_FichasControlCalidad_FichaId_NumeroRonda",
                table: "FichasControlCalidad",
                columns: new[] { "FichaId", "NumeroRonda" });

            migrationBuilder.CreateIndex(
                name: "IX_FichasControlCalidad_TecnicoCCId",
                table: "FichasControlCalidad",
                column: "TecnicoCCId");

            migrationBuilder.CreateIndex(
                name: "IX_FichasObservacionesCC_FichaControlCalidadId",
                table: "FichasObservacionesCC",
                column: "FichaControlCalidadId");

            migrationBuilder.CreateIndex(
                name: "IX_FichasObservacionesCC_FichaId_Resuelta",
                table: "FichasObservacionesCC",
                columns: new[] { "FichaId", "Resuelta" });

            migrationBuilder.AddForeignKey(
                name: "FK_Fichas_AspNetUsers_AsignadoPorId",
                table: "Fichas",
                column: "AsignadoPorId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Fichas_AspNetUsers_TecnicoControlCalidadId",
                table: "Fichas",
                column: "TecnicoControlCalidadId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Fichas_AspNetUsers_AsignadoPorId",
                table: "Fichas");

            migrationBuilder.DropForeignKey(
                name: "FK_Fichas_AspNetUsers_TecnicoControlCalidadId",
                table: "Fichas");

            migrationBuilder.DropTable(
                name: "FichasObservacionesCC");

            migrationBuilder.DropTable(
                name: "FichasControlCalidad");

            migrationBuilder.DropIndex(
                name: "IX_Fichas_AsignadoPorId",
                table: "Fichas");

            migrationBuilder.DropIndex(
                name: "IX_Fichas_TecnicoControlCalidadId",
                table: "Fichas");

            migrationBuilder.DropIndex(
                name: "IX_Fichas_TecnicoControlCalidadId_JornadaId",
                table: "Fichas");

            migrationBuilder.DropColumn(
                name: "AsignadoPorId",
                table: "Fichas");

            migrationBuilder.DropColumn(
                name: "FechaAsignacionCC",
                table: "Fichas");

            migrationBuilder.DropColumn(
                name: "FechaUltimaRevisionCC",
                table: "Fichas");

            migrationBuilder.DropColumn(
                name: "TecnicoControlCalidadId",
                table: "Fichas");
        }
    }
}
