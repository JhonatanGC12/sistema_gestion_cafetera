using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Infrastructure.Data;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// SDGCC-54: las reglas se convierten en calendario guardado y cada evento programa
    /// sus dos notificaciones (RN-03). Usa SQLite en memoria con las migraciones reales
    /// y un reloj fijo: "hoy" es siempre el 1 de febrero de 2026.
    /// </summary>
    public class CalendarioGeneradorServiceTests : IDisposable
    {
        private static readonly DateTime Hoy = new DateTime(2026, 2, 1);

        private readonly BaseDeDatosDePrueba _bd = new BaseDeDatosDePrueba();

        public void Dispose() => _bd.Dispose();

        private CalendarioGeneradorService CrearServicio(AppDbContext db, bool incluirPasadas = false)
        {
            var configuracion = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    [CalendarioGeneradorService.ClaveIncluirPasadas] = incluirPasadas ? "true" : "false"
                })
                .Build();

            var notificaciones = new NotificacionService(
                new NotificacionRepository(db), new WhatsAppFalso(), NullLogger<NotificacionService>.Instance);

            return new CalendarioGeneradorService(
                new ReglaFertilizacionRepository(db),
                new CalendarioHistorialRepository(db),
                notificaciones,
                new RelojFijo(Hoy),
                configuracion,
                NullLogger<CalendarioGeneradorService>.Instance);
        }

        private async Task<int> Asegurar(int idCultivo, bool incluirPasadas = false)
        {
            using var db = _bd.CrearContexto();
            var cultivo = await db.Cultivos.FindAsync(idCultivo);
            return await CrearServicio(db, incluirPasadas).AsegurarAsync(cultivo);
        }

        private List<DateTime> FechasDeEventos(int idCultivo)
        {
            using var db = _bd.CrearContexto();
            return db.EventosCalendario.AsNoTracking()
                .Where(e => e.IdCultivo == idCultivo)
                .OrderBy(e => e.FechaRecomendada)
                .Select(e => e.FechaRecomendada)
                .ToList();
        }

        [Fact]
        public async Task GeneraYGuardaLosEventos_ConInsumoYCantidadDeLaRegla()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A", "kg");
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 400, cantidad: 2.5f);
            var cultivo = _bd.CrearCultivo(fechaSiembra: new DateTime(2025, 1, 15)); // siembra + 400 días = 19-feb-2026

            var creados = await Asegurar(cultivo);

            Assert.Equal(1, creados);
            using var db = _bd.CrearContexto();
            var evento = db.EventosCalendario.AsNoTracking().Single();
            Assert.Equal(new DateTime(2026, 2, 19), evento.FechaRecomendada);
            Assert.Equal(insumo, evento.IdInsumo);
            Assert.Equal(2.5f, evento.CantidadAplicar);
            Assert.Equal(cultivo, evento.IdCultivo);
        }

        [Fact] // RN-03 / CA-03: dos alertas por evento, una semana antes y el día de la aplicación
        public async Task CadaEvento_ProgramaSusDosNotificaciones()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 400);
            var cultivo = _bd.CrearCultivo(fechaSiembra: new DateTime(2025, 1, 15)); // evento: 19-feb-2026

            await Asegurar(cultivo);

            using var db = _bd.CrearContexto();
            var notificaciones = db.Notificaciones.AsNoTracking().OrderBy(n => n.FechaProgramada).ToList();
            Assert.Equal(2, notificaciones.Count);
            Assert.Equal(new DateTime(2026, 2, 12), notificaciones[0].FechaProgramada);
            Assert.Equal(new DateTime(2026, 2, 19), notificaciones[1].FechaProgramada);
            Assert.All(notificaciones, n => Assert.Equal("Pendiente", n.EstadoEnvio));
        }

        [Fact] // GET /calendario y el registro del cultivo pueden llamar varias veces: no se duplica nada
        public async Task EsIdempotente_LaSegundaLlamadaNoDuplicaNada()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 400, intervaloDias: 30, repeticiones: 3);
            var cultivo = _bd.CrearCultivo(fechaSiembra: new DateTime(2025, 1, 15));

            var primera = await Asegurar(cultivo);
            var segunda = await Asegurar(cultivo);

            Assert.Equal(3, primera);
            Assert.Equal(0, segunda);
            using var db = _bd.CrearContexto();
            Assert.Equal(3, db.EventosCalendario.Count());
            Assert.Equal(6, db.Notificaciones.Count());
        }

        [Fact]
        public async Task PorDefecto_NoAgendaAplicacionesQueYaPasaron()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            // siembra 15-ene-2025: +0 = 15-ene-2025 (pasada), +400 = 19-feb-2026 (futura)
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 0);
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 400);
            var cultivo = _bd.CrearCultivo(fechaSiembra: new DateTime(2025, 1, 15));

            await Asegurar(cultivo);

            Assert.Equal(new[] { new DateTime(2026, 2, 19) }, FechasDeEventos(cultivo).ToArray());
        }

        [Fact]
        public async Task ConIncluirPasadas_AgendaTodoElPlanDesdeLaSiembra()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 0);
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 400);
            var cultivo = _bd.CrearCultivo(fechaSiembra: new DateTime(2025, 1, 15));

            await Asegurar(cultivo, incluirPasadas: true);

            Assert.Equal(
                new[] { new DateTime(2025, 1, 15), new DateTime(2026, 2, 19) },
                FechasDeEventos(cultivo).ToArray());
        }

        [Fact] // la aplicación de "hoy" sí cuenta
        public async Task LaAplicacionDeHoy_SeIncluye()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 10);
            var cultivo = _bd.CrearCultivo(fechaSiembra: Hoy.AddDays(-10));

            Assert.Equal(1, await Asegurar(cultivo));
        }

        [Fact]
        public async Task SoloAplicaLasReglasDelTipoDeCultivo_SinDistinguirMayusculas()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            _bd.AgregarRegla("castillo", insumo, diasDesdeSiembra: 400);
            _bd.AgregarRegla("Caturra", insumo, diasDesdeSiembra: 410);
            var cultivo = _bd.CrearCultivo(tipoCultivo: "CASTILLO", fechaSiembra: new DateTime(2025, 1, 15));

            await Asegurar(cultivo);

            Assert.Equal(new[] { new DateTime(2026, 2, 19) }, FechasDeEventos(cultivo).ToArray());
        }

        [Fact]
        public async Task SinReglasParaElTipo_NoGeneraNada()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            _bd.AgregarRegla("Caturra", insumo, diasDesdeSiembra: 400);
            var cultivo = _bd.CrearCultivo(tipoCultivo: "Castillo");

            Assert.Equal(0, await Asegurar(cultivo));
        }

        [Fact] // contrato: el calendario es para un cultivo sano
        public async Task CultivoNoSano_NoGeneraNada()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 400);
            var cultivo = _bd.CrearCultivo(estadoSalud: "Enfermo");

            Assert.Equal(0, await Asegurar(cultivo));
        }

        [Fact]
        public async Task Invalidar_BorraElCalendarioYSusNotificaciones_YPermiteRegenerar()
        {
            var insumo = _bd.CrearInsumo("Fertilizante demo A");
            _bd.AgregarRegla("Castillo", insumo, diasDesdeSiembra: 400);
            var cultivo = _bd.CrearCultivo(fechaSiembra: new DateTime(2025, 1, 15));
            await Asegurar(cultivo);

            using (var db = _bd.CrearContexto())
                await CrearServicio(db).InvalidarAsync(cultivo);

            using (var db = _bd.CrearContexto())
            {
                Assert.Empty(db.EventosCalendario);
                Assert.Empty(db.Notificaciones); // ON DELETE CASCADE
            }

            Assert.Equal(1, await Asegurar(cultivo));
        }

        [Fact]
        public async Task Asegurar_ConCultivoNulo_LanzaExcepcion()
        {
            using var db = _bd.CrearContexto();

            await Assert.ThrowsAsync<ArgumentNullException>(() => CrearServicio(db).AsegurarAsync(null));
        }
    }
}
