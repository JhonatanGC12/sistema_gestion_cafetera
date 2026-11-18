using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Controllers;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Infrastructure.Data;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// RF-02 (lado lectura) · CP-07 y CP-08 · CA-02:
    /// GET /api/v1/cultivos/{id}/calendario valida el cultivo y devuelve las fechas guardadas.
    /// Usa SQLite en memoria con las migraciones reales; no depende de otras pruebas.
    /// </summary>
    public class CalendarioTests : IDisposable
    {
        private readonly BdEnMemoria _bd = new BdEnMemoria();

        public void Dispose() => _bd.Dispose();

        private async Task<IActionResult> Consultar(int idCultivo)
        {
            using var db = _bd.CrearContexto();
            var servicio = new CalendarioService(new CultivoRepository(db), new CalendarioHistorialRepository(db));
            var controller = new CalendarioController(servicio);
            return await controller.Obtener(idCultivo);
        }

        private static CalendarioResponse ComoCalendario(IActionResult resultado)
        {
            var ok = Assert.IsType<OkObjectResult>(resultado);
            return Assert.IsType<CalendarioResponse>(ok.Value);
        }

        private static string Mensaje(object cuerpo) =>
            (string)cuerpo.GetType().GetProperty("mensaje").GetValue(cuerpo);

        // ---------- CP-07 ----------

        [Fact] // CP-07: cultivo existente y sano -> 200 con fecha, insumo y cantidad (ordenado por fecha)
        public async Task CultivoSano_DevuelveElCalendarioOrdenadoPorFecha()
        {
            var id = _bd.CrearCultivo();
            _bd.AgregarEvento(id, new DateTime(2026, 12, 15), insumo: "Cal dolomita", cantidad: 1f);
            _bd.AgregarEvento(id, new DateTime(2026, 11, 15), insumo: "Urea", cantidad: 2.5f);

            var calendario = ComoCalendario(await Consultar(id));

            Assert.Equal(2, calendario.Calendario.Count);
            Assert.Equal("2026-11-15", calendario.Calendario[0].FechaAplicacion);
            Assert.Equal("Urea", calendario.Calendario[0].Insumo);
            Assert.Equal("2.5", calendario.Calendario[0].Cantidad);
            Assert.Equal("2026-12-15", calendario.Calendario[1].FechaAplicacion);
            Assert.Equal("Cal dolomita", calendario.Calendario[1].Insumo);
            Assert.Equal("1", calendario.Calendario[1].Cantidad);
        }

        [Fact]
        public async Task CultivoSanoSinEventos_Devuelve200ConListaVacia()
        {
            var id = _bd.CrearCultivo();

            var calendario = ComoCalendario(await Consultar(id));

            Assert.Empty(calendario.Calendario);
        }

        [Fact]
        public async Task SoloDevuelveLosEventosDelCultivoConsultado()
        {
            var idA = _bd.CrearCultivo();
            var idB = _bd.CrearCultivo();
            _bd.AgregarEvento(idA, new DateTime(2026, 11, 15), insumo: "Urea");
            _bd.AgregarEvento(idB, new DateTime(2026, 11, 20), insumo: "Potasio");

            var calendario = ComoCalendario(await Consultar(idA));

            var item = Assert.Single(calendario.Calendario);
            Assert.Equal("Urea", item.Insumo);
        }

        [Fact]
        public async Task EventoSinInsumo_DevuelveInsumoVacio_SinFallar()
        {
            var id = _bd.CrearCultivo();
            _bd.AgregarEvento(id, new DateTime(2026, 11, 15), insumo: null);

            var item = Assert.Single(ComoCalendario(await Consultar(id)).Calendario);

            Assert.Equal(string.Empty, item.Insumo);
        }

        [Fact]
        public async Task EstadoSano_NoDistingueMayusculasDeMinusculas()
        {
            var id = _bd.CrearCultivo(estadoSalud: "sano");

            Assert.IsType<OkObjectResult>(await Consultar(id));
        }

        // ---------- CP-08 ----------

        [Fact] // CP-08: cultivo que no existe -> 404
        public async Task CultivoInexistente_Devuelve404()
        {
            var resultado = await Consultar(999999);

            var noEncontrado = Assert.IsType<NotFoundObjectResult>(resultado);
            Assert.Contains("no existe", Mensaje(noEncontrado.Value));
        }

        [Fact] // CP-08: cultivo no sano -> 400 con motivo
        public async Task CultivoNoSano_Devuelve400ConElMotivo()
        {
            var id = _bd.CrearCultivo(estadoSalud: "Enfermo");

            var resultado = await Consultar(id);

            var rechazo = Assert.IsType<BadRequestObjectResult>(resultado);
            Assert.Contains("sano", Mensaje(rechazo.Value));
        }

        [Fact] // EstadoSalud es nullable en la BD: sin estado no se considera sano
        public async Task CultivoSinEstadoDeSalud_Devuelve400()
        {
            var id = _bd.CrearCultivo(estadoSalud: null);

            Assert.IsType<BadRequestObjectResult>(await Consultar(id));
        }

        // ---------- CA-02 ----------

        [Fact] // CA-02 / D-03: solo "calendario" y por ítem solo fechaAplicacion, insumo, cantidad (sin precios)
        public async Task LaRespuesta_NoIncluyePreciosNiPresupuesto()
        {
            var id = _bd.CrearCultivo();
            _bd.AgregarEvento(id, new DateTime(2026, 11, 15));

            var calendario = ComoCalendario(await Consultar(id));
            var json = JsonSerializer.Serialize(calendario, new JsonSerializerOptions(JsonSerializerDefaults.Web));

            using var documento = JsonDocument.Parse(json);
            Assert.Single(documento.RootElement.EnumerateObject());

            var primerItem = documento.RootElement.GetProperty("calendario").EnumerateArray().First();
            Assert.Equal(
                new[] { "fechaAplicacion", "insumo", "cantidad" },
                primerItem.EnumerateObject().Select(p => p.Name).ToArray());
        }

        // ---------- soporte ----------

        /// <summary>SQLite en memoria con el esquema real. Clase privada: no choca con otros archivos de Tests/.</summary>
        private sealed class BdEnMemoria : IDisposable
        {
            private readonly SqliteConnection _conexion;

            public BdEnMemoria()
            {
                _conexion = new SqliteConnection("DataSource=:memory:");
                _conexion.Open();

                using var db = CrearContexto();
                db.Database.Migrate();
            }

            public AppDbContext CrearContexto() =>
                new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion).Options);

            /// <summary>Crea Usuario -> Finca -> Cultivo y devuelve el IdCultivo.</summary>
            public int CrearCultivo(string estadoSalud = "Sano")
            {
                using var db = CrearContexto();

                var cultivo = new CultivoLote
                {
                    Finca = new Finca { Usuario = new Usuario { TelefonoContacto = "3001234567" } },
                    TipoCultivo = "Castillo",
                    EdadCultivo = 12,
                    FechaSiembra = new DateTime(2025, 11, 10),
                    EstadoSalud = estadoSalud
                };

                db.Cultivos.Add(cultivo);
                db.SaveChanges();
                return cultivo.IdCultivo;
            }

            public void AgregarEvento(int idCultivo, DateTime fecha, string insumo = "Urea", float cantidad = 2.5f)
            {
                using var db = CrearContexto();

                db.EventosCalendario.Add(new EventoCalendario
                {
                    IdCultivo = idCultivo,
                    Insumo = insumo == null ? null : new Insumo { NombreDescripcion = insumo },
                    FechaRecomendada = fecha,
                    CantidadAplicar = cantidad
                });
                db.SaveChanges();
            }

            public void Dispose() => _conexion.Dispose();
        }
    }
}