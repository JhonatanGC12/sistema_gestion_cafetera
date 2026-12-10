using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_gestion_cafetera.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarUnidadMedidaAInsumo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UnidadMedida",
                table: "Insumos",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnidadMedida",
                table: "Insumos");
        }
    }
}
