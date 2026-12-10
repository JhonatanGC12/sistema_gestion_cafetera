using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_gestion_cafetera.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarNombreUbicacionAFinca : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Nombre",
                table: "Fincas",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Ubicacion",
                table: "Fincas",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Nombre",
                table: "Fincas");

            migrationBuilder.DropColumn(
                name: "Ubicacion",
                table: "Fincas");
        }
    }
}
