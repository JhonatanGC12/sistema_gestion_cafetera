using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Controllers;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Infrastructure.Data;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// RF-03 / RN-03 / CA-03: el servicio programa dos alertas por evento
    /// (una semana antes y el día) y las despacha por WhatsApp.
    /// </summary>
    public class NotificacionServiceTests : IDisposable
    {
        private readonly BaseDeDatosDePrueba _bd = new BaseDeDatosDePrueba();
        private readonly WhatsAppFalso _whatsApp = new WhatsAppFalso();

        public void Dispose() => _bd.Dispose();

        private NotificacionService CrearServicio(AppDbContext db) =>
            new NotificacionService(new NotificacionRepository(db), _whatsApp, NullLogger<NotificacionService>.Instance);

        private async Task Programar(int idEvento)
        {
            using var db = _bd.CrearContexto();
            var evento = db.EventosCalendario.Find(idEvento);
            await CrearServicio(db).ProgramarAsync(evento);
        }

        private async Task<DespachoNotificacionesResponse> Despachar(DateTime fecha)
        {
            using var db = _bd.CrearContexto();
            return await CrearServicio(db).DespacharAsync(fecha);
        }

        private List<Notificacion> LeerNotificaciones()
        {
            using var db = _bd.CrearContexto();
            return db.Notificaciones.AsNoTracking().ToList().OrderBy(n => n.FechaProgramada).ToList();
        }

        // ---------- Programar (RN-03) ----------

        [Fact]
        public async Task Programar_CreaDosNotificaciones_UnaSemanaAntesYElDiaDeLaAplicacion()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15));

            await Programar(idEvento);

            var notificaciones = LeerNotificaciones();
            Assert.Equal(2, notificaciones.Count);
            Assert.Equal(new DateTime(2026, 11, 8), notificaciones[0].FechaProgramada);
            Assert.Equal(new DateTime(2026, 11, 15), notificaciones[1].FechaProgramada);
            Assert.All(notificaciones, n => Assert.Equal("Pendiente", n.EstadoEnvio));
            Assert.All(notificaciones, n => Assert.Equal(idEvento, n.IdEvento));
        }

        [Fact]
        public async Task Programar_EventoSinGuardar_LanzaExcepcion()
        {
            using var db = _bd.CrearContexto();
            var servicio = CrearServicio(db);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                servicio.ProgramarAsync(new EventoCalendario { FechaRecomendada = new DateTime(2026, 11, 15) }));
        }

        // ---------- Despachar ----------

        [Fact] // CA-03: aditivo para el 15, el sistema marca el día 8 -> primera alerta
        public async Task Despachar_ElDia8_ParaUnAditivoDelDia15_EnviaLaPrimeraAlertaPorWhatsApp()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15), telefono: "573001234567");
            await Programar(idEvento);

            var resultado = await Despachar(new DateTime(2026, 11, 8));

            Assert.Equal(1, resultado.Encoladas);
            Assert.Equal(1, resultado.Enviadas);
            Assert.Equal(0, resultado.Pendientes);

            var envio = Assert.Single(_whatsApp.Enviados);
            Assert.Equal("573001234567", envio.Numero);
            Assert.Contains("Urea", envio.Mensaje);
            Assert.Contains("7 días", envio.Mensaje);
            Assert.Contains("2.5", envio.Mensaje);

            var notificaciones = LeerNotificaciones();
            Assert.Equal("Enviado", notificaciones[0].EstadoEnvio);   // la del día 8
            Assert.Equal("Pendiente", notificaciones[1].EstadoEnvio); // la del día 15 aún no
        }

        [Fact]
        public async Task Despachar_AntesDeLaPrimeraAlerta_NoEnviaNada()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15));
            await Programar(idEvento);

            var resultado = await Despachar(new DateTime(2026, 11, 7));

            Assert.Equal(0, resultado.Encoladas);
            Assert.Empty(_whatsApp.Enviados);
            Assert.All(LeerNotificaciones(), n => Assert.Equal("Pendiente", n.EstadoEnvio));
        }

        [Fact]
        public async Task Despachar_EnLaFechaConcreta_EnviaLaSegundaAlerta()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15));
            await Programar(idEvento);

            await Despachar(new DateTime(2026, 11, 8));
            var resultado = await Despachar(new DateTime(2026, 11, 15));

            Assert.Equal(1, resultado.Enviadas);
            Assert.Equal(2, _whatsApp.Enviados.Count);
            Assert.Contains("hoy", _whatsApp.Enviados[1].Mensaje);
            Assert.All(LeerNotificaciones(), n => Assert.Equal("Enviado", n.EstadoEnvio));
        }

        [Fact]
        public async Task Despachar_DosVecesElMismoDia_NoReenviaLasYaEnviadas()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15));
            await Programar(idEvento);

            await Despachar(new DateTime(2026, 11, 8));
            var segundo = await Despachar(new DateTime(2026, 11, 8));

            Assert.Equal(0, segundo.Encoladas);
            Assert.Single(_whatsApp.Enviados);
        }

        [Fact] // RNF-01: si no se pudo enviar, queda pendiente y se reintenta
        public async Task Despachar_SiWhatsAppFalla_DejaLaNotificacionPendiente_YLaReintentaDespues()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15));
            await Programar(idEvento);

            _whatsApp.Fallar = true;
            var intento1 = await Despachar(new DateTime(2026, 11, 8));

            Assert.Equal(1, intento1.Encoladas);
            Assert.Equal(0, intento1.Enviadas);
            Assert.Equal(1, intento1.Pendientes);
            Assert.All(LeerNotificaciones(), n => Assert.Equal("Pendiente", n.EstadoEnvio));

            _whatsApp.Fallar = false;
            var intento2 = await Despachar(new DateTime(2026, 11, 9));

            Assert.Equal(1, intento2.Enviadas);
            Assert.Equal("Enviado", LeerNotificaciones()[0].EstadoEnvio);
        }

        [Fact]
        public async Task Despachar_UsuarioSinTelefono_NoEnvia_NiMarcaComoEnviado()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15), telefono: null);
            await Programar(idEvento);

            var resultado = await Despachar(new DateTime(2026, 11, 8));

            Assert.Equal(1, resultado.Encoladas);
            Assert.Equal(0, resultado.Enviadas);
            Assert.Equal(1, resultado.Pendientes);
            Assert.Empty(_whatsApp.Enviados);
            Assert.Equal("Pendiente", LeerNotificaciones()[0].EstadoEnvio);
        }

        [Fact]
        public async Task Despachar_EventoSinInsumo_NoFalla_YEnviaElMensaje()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15), insumo: null);
            await Programar(idEvento);

            var resultado = await Despachar(new DateTime(2026, 11, 8));

            Assert.Equal(1, resultado.Enviadas);
            Assert.Contains("un insumo", Assert.Single(_whatsApp.Enviados).Mensaje);
        }

        [Fact]
        public async Task Despachar_NotificacionAtrasada_SeEnviaCuandoSeDespachaDespues()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15));
            await Programar(idEvento);

            // El despachador no corrió el 8 ni el 15: el 20 se entregan las dos pendientes.
            var resultado = await Despachar(new DateTime(2026, 11, 20));

            Assert.Equal(2, resultado.Encoladas);
            Assert.Equal(2, resultado.Enviadas);
            Assert.All(_whatsApp.Enviados, e => Assert.Contains("estaba programada", e.Mensaje));
        }
    }

    /// <summary>CP-10: el controller responde 202 Accepted con "Notificaciones encoladas para envío".</summary>
    public class NotificacionesControllerTests : IDisposable
    {
        private readonly BaseDeDatosDePrueba _bd = new BaseDeDatosDePrueba();

        public void Dispose() => _bd.Dispose();

        [Fact]
        public async Task Despachar_Devuelve202Accepted_ConElMensajeDelContrato()
        {
            using var db = _bd.CrearContexto();
            var servicio = new NotificacionService(
                new NotificacionRepository(db), new WhatsAppFalso(), NullLogger<NotificacionService>.Instance);
            var controller = new NotificacionesController(servicio, TimeProvider.System);

            var resultado = await controller.Despachar();

            var aceptado = Assert.IsType<AcceptedResult>(resultado);
            Assert.Equal(202, aceptado.StatusCode);
            var cuerpo = Assert.IsType<DespachoNotificacionesResponse>(aceptado.Value);
            Assert.Equal("Notificaciones encoladas para envío", cuerpo.Mensaje);
            Assert.Equal(0, cuerpo.Encoladas);
        }
    }
}
