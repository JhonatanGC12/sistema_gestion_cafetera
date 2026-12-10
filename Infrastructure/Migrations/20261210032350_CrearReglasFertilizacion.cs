using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_gestion_cafetera.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CrearReglasFertilizacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReglasFertilizacion",
                columns: table => new
                {
                    IdRegla = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TipoCultivo = table.Column<string>(type: "TEXT", nullable: true),
                    IdInsumo = table.Column<int>(type: "INTEGER", nullable: false),
                    EdadMinimaMeses = table.Column<int>(type: "INTEGER", nullable: false),
                    EdadMaximaMeses = table.Column<int>(type: "INTEGER", nullable: true),
                    DiasDesdeSiembra = table.Column<int>(type: "INTEGER", nullable: false),
                    IntervaloDias = table.Column<int>(type: "INTEGER", nullable: false),
                    Repeticiones = table.Column<int>(type: "INTEGER", nullable: false),
                    CantidadAplicar = table.Column<float>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReglasFertilizacion", x => x.IdRegla);
                    table.ForeignKey(
                        name: "FK_ReglasFertilizacion_Insumos_IdInsumo",
                        column: x => x.IdInsumo,
                        principalTable: "Insumos",
                        principalColumn: "IdInsumo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReglasFertilizacion_IdInsumo",
                table: "ReglasFertilizacion",
                column: "IdInsumo");

            migrationBuilder.CreateIndex(
                name: "IX_ReglasFertilizacion_TipoCultivo",
                table: "ReglasFertilizacion",
                column: "TipoCultivo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReglasFertilizacion");
        }
    }
}
