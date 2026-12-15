using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SurveyCat.Backend.Migrations
{
    /// <inheritdoc />
    public partial class UpdateBarrioComarcaCaserioEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EsBarrio",
                table: "Caserios");

            migrationBuilder.DropColumn(
                name: "EsBarrio",
                table: "BarriosComarcas");

            migrationBuilder.AddColumn<int>(
                name: "TipoUnidadId",
                table: "Caserios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TipoUnidadId",
                table: "BarriosComarcas",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Caserios_TipoUnidadId",
                table: "Caserios",
                column: "TipoUnidadId");

            migrationBuilder.CreateIndex(
                name: "IX_BarriosComarcas_TipoUnidadId",
                table: "BarriosComarcas",
                column: "TipoUnidadId");

            migrationBuilder.AddForeignKey(
                name: "FK_BarriosComarcas_Diccionarios_TipoUnidadId",
                table: "BarriosComarcas",
                column: "TipoUnidadId",
                principalTable: "Diccionarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Caserios_Diccionarios_TipoUnidadId",
                table: "Caserios",
                column: "TipoUnidadId",
                principalTable: "Diccionarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BarriosComarcas_Diccionarios_TipoUnidadId",
                table: "BarriosComarcas");

            migrationBuilder.DropForeignKey(
                name: "FK_Caserios_Diccionarios_TipoUnidadId",
                table: "Caserios");

            migrationBuilder.DropIndex(
                name: "IX_Caserios_TipoUnidadId",
                table: "Caserios");

            migrationBuilder.DropIndex(
                name: "IX_BarriosComarcas_TipoUnidadId",
                table: "BarriosComarcas");

            migrationBuilder.DropColumn(
                name: "TipoUnidadId",
                table: "Caserios");

            migrationBuilder.DropColumn(
                name: "TipoUnidadId",
                table: "BarriosComarcas");

            migrationBuilder.AddColumn<bool>(
                name: "EsBarrio",
                table: "Caserios",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "EsBarrio",
                table: "BarriosComarcas",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
