using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Infrastructure.Data;
using sistema_gestion_cafetera.Infrastructure.Seed;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// SDGCC-78 · RNF-03 · CP-07 / CA-02: el calendario calculado por el sistema debe coincidir
    /// EXACTAMENTE con el "caso de prueba maestro" del stakeholder (SDGCC-55).
    ///
    /// Recorre toda la tubería real: catálogo (reglas) -> cultivo -> generación -> calendario guardado
    /// -> GET /calendario (fecha, insumo y cantidad como texto).
    ///
    /// CÓMO ACTIVARLA cuando llegue el caso maestro:
    ///   1) Llenar Tests/CasoMaestro/caso_maestro.json (ver sus instrucciones).
    ///   2) Quitar el argumento Skip del atributo [Fact] de abajo.
    ///   3) Correr dotnet test. Si falla, el mensaje muestra qué fila difiere.
    /// </summary>
    public class CasoMaestroTests : IDisposable
    {
        private readonly BaseDeDatosDePrueba _bd = new BaseDeDatosDePrueba();

        public void Dispose() => _bd.Dispose();

        private class CasoDto
        {
            public EntradaDto Entrada { get; set; }
            public List<FilaDto> Esperado { get; set; } = new List<FilaDto>();
        }

        private class EntradaDto
        {
            public string TipoCultivo { get; set; }
            public int EdadMeses { get; set; }
            public DateTime FechaSiembra { get; set; }
            public DateTime Hoy { get; set; }
        }

        private class FilaDto
        {
            public string FechaAplicacion { get; set; }
            public string Insumo { get; set; }
            public string Cantidad { get; set; }
        }

        [Fact(Skip = "Pendiente SDGCC-55: quitar Skip cuando caso_maestro.json tenga el caso real del stakeholder.")]
        public async Task ElCalendarioCoincideConElCasoMaestro()
        {
            var ruta = Path.Combine(HistorialApiFactory.BuscarRaizDelProyecto(), "Tests", "CasoMaestro", "caso_maestro.json");
            var json = await File.ReadAllTextAsync(ruta);
            var opciones = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var caso = JsonSerializer.Deserialize<CasoDto>(json, opciones);

            Assert.True(caso.Esperado.Count > 0, "caso_maestro.json no tiene filas en 'esperado': el caso maestro aún no está cargado.");
            Assert.False(string.IsNullOrWhiteSpace(caso.Entrada.TipoCultivo), "Falta entrada.tipoCultivo en caso_maestro.json.");

            // 1) Reglas del caso (mismo formato que el catálogo)
            using (var db = _bd.CrearContexto())
            {
                var carga = await CatalogoSeeder.CargarAsync(db, json);
                Assert.True(carga.Exito, "Reglas del caso maestro inválidas: " + string.Join(" | ", carga.Errores));
            }

            // 2) Cultivo del caso
            var idCultivo = _bd.CrearCultivo(caso.Entrada.TipoCultivo, caso.Entrada.EdadMeses, caso.Entrada.FechaSiembra);

            // 3) Calendario con la tubería real y "hoy" fijo
            using var contexto = _bd.CrearContexto();
            var configuracion = new ConfigurationBuilder().Build();
            var generador = new CalendarioGeneradorService(
                new ReglaFertilizacionRepository(contexto),
                new CalendarioHistorialRepository(contexto),
                new NotificacionService(new NotificacionRepository(contexto), new WhatsAppFalso(), NullLogger<NotificacionService>.Instance),
                new RelojFijo(caso.Entrada.Hoy),
                configuracion,
                NullLogger<CalendarioGeneradorService>.Instance);
            var servicio = new CalendarioService(new CultivoRepository(contexto), new CalendarioHistorialRepository(contexto), generador);

            var resultado = await servicio.ObtenerAsync(idCultivo);

            Assert.True(resultado.Exito, resultado.Mensaje);
            var obtenido = resultado.Valor.Calendario
                .Select(c => $"{c.FechaAplicacion} | {c.Insumo} | {c.Cantidad}")
                .ToList();
            var esperado = caso.Esperado
                .Select(f => $"{f.FechaAplicacion} | {f.Insumo} | {f.Cantidad}")
                .ToList();

            Assert.Equal(esperado, obtenido); // RNF-03: coincidencia exacta, fila por fila
        }
    }
}
