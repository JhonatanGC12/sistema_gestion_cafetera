using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace sistema_gestion_cafetera.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CreacionInicialTablas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Insumos",
                columns: table => new
                {
                    IdInsumo = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NombreDescripcion = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Insumos", x => x.IdInsumo);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    IdUsuario = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TelefonoContacto = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.IdUsuario);
                });

            migrationBuilder.CreateTable(
                name: "Fincas",
                columns: table => new
                {
                    IdFinca = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IdUsuario = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fincas", x => x.IdFinca);
                    table.ForeignKey(
                        name: "FK_Fincas_Usuarios_IdUsuario",
                        column: x => x.IdUsuario,
                        principalTable: "Usuarios",
                        principalColumn: "IdUsuario",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Cultivos",
                columns: table => new
                {
                    IdCultivo = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IdFinca = table.Column<int>(type: "INTEGER", nullable: false),
                    TipoCultivo = table.Column<string>(type: "TEXT", nullable: true),
                    EdadCultivo = table.Column<int>(type: "INTEGER", nullable: false),
                    FechaSiembra = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EstadoSalud = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cultivos", x => x.IdCultivo);
                    table.ForeignKey(
                        name: "FK_Cultivos_Fincas_IdFinca",
                        column: x => x.IdFinca,
                        principalTable: "Fincas",
                        principalColumn: "IdFinca",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EventosCalendario",
                columns: table => new
                {
                    IdEvento = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IdCultivo = table.Column<int>(type: "INTEGER", nullable: false),
                    IdInsumo = table.Column<int>(type: "INTEGER", nullable: true),
                    FechaRecomendada = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CantidadAplicar = table.Column<float>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventosCalendario", x => x.IdEvento);
                    table.ForeignKey(
                        name: "FK_EventosCalendario_Cultivos_IdCultivo",
                        column: x => x.IdCultivo,
                        principalTable: "Cultivos",
                        principalColumn: "IdCultivo",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EventosCalendario_Insumos_IdInsumo",
                        column: x => x.IdInsumo,
                        principalTable: "Insumos",
                        principalColumn: "IdInsumo");
                });

            migrationBuilder.CreateTable(
                name: "RegistrosHistorial",
                columns: table => new
                {
                    IdHistorial = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IdCultivo = table.Column<int>(type: "INTEGER", nullable: false),
                    DescripcionTexto = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosHistorial", x => x.IdHistorial);
                    table.ForeignKey(
                        name: "FK_RegistrosHistorial_Cultivos_IdCultivo",
                        column: x => x.IdCultivo,
                        principalTable: "Cultivos",
                        principalColumn: "IdCultivo",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notificaciones",
                columns: table => new
                {
                    IdNotificacion = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IdEvento = table.Column<int>(type: "INTEGER", nullable: false),
                    FechaProgramada = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EstadoEnvio = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificaciones", x => x.IdNotificacion);
                    table.ForeignKey(
                        name: "FK_Notificaciones_EventosCalendario_IdEvento",
                        column: x => x.IdEvento,
                        principalTable: "EventosCalendario",
                        principalColumn: "IdEvento",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cultivos_IdFinca",
                table: "Cultivos",
                column: "IdFinca");

            migrationBuilder.CreateIndex(
                name: "IX_EventosCalendario_IdCultivo",
                table: "EventosCalendario",
                column: "IdCultivo");

            migrationBuilder.CreateIndex(
                name: "IX_EventosCalendario_IdInsumo",
                table: "EventosCalendario",
                column: "IdInsumo");

            migrationBuilder.CreateIndex(
                name: "IX_Fincas_IdUsuario",
                table: "Fincas",
                column: "IdUsuario");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_IdEvento",
                table: "Notificaciones",
                column: "IdEvento");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosHistorial_IdCultivo",
                table: "RegistrosHistorial",
                column: "IdCultivo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notificaciones");

            migrationBuilder.DropTable(
                name: "RegistrosHistorial");

            migrationBuilder.DropTable(
                name: "EventosCalendario");

            migrationBuilder.DropTable(
                name: "Cultivos");

            migrationBuilder.DropTable(
                name: "Insumos");

            migrationBuilder.DropTable(
                name: "Fincas");

            migrationBuilder.DropTable(
                name: "Usuarios");
        }
    }
}
