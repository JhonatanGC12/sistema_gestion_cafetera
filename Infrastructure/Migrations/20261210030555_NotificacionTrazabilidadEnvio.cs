using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_gestion_cafetera.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NotificacionTrazabilidadEnvio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DetalleError",
                table: "Notificaciones",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaEstado",
                table: "Notificaciones",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdMensajeProveedor",
                table: "Notificaciones",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_IdMensajeProveedor",
                table: "Notificaciones",
                column: "IdMensajeProveedor");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notificaciones_IdMensajeProveedor",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "DetalleError",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "FechaEstado",
                table: "Notificaciones");

            migrationBuilder.DropColumn(
                name: "IdMensajeProveedor",
                table: "Notificaciones");
        }
    }
}
