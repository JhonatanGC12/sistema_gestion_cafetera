using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Infrastructure.Data;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// SDGCC-89: el despacho guarda el id del mensaje de Meta y el webhook-estado
    /// hace avanzar el estado de la notificación (Enviado -> Entregado -> Leido / Fallido).
    /// </summary>
    public class NotificacionesWebhookTests : IDisposable
    {
        private readonly BaseDeDatosDePrueba _bd = new BaseDeDatosDePrueba();
        private readonly WhatsAppFalso _whatsApp = new WhatsAppFalso();
        private static readonly DateTime Ahora = new DateTime(2026, 11, 8, 9, 0, 0);

        public void Dispose() => _bd.Dispose();

        private NotificacionService CrearServicio(AppDbContext db) =>
            new NotificacionService(new NotificacionRepository(db), _whatsApp, NullLogger<NotificacionService>.Instance);

        private async Task<int> CrearEnviadaConId(string idMensaje)
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15));
            using (var db = _bd.CrearContexto())
            {
                var evento = db.EventosCalendario.Find(idEvento);
                await CrearServicio(db).ProgramarAsync(evento);
            }

            using (var db = _bd.CrearContexto())
            {
                var primera = db.Notificaciones.OrderBy(n => n.FechaProgramada).First();
                primera.EstadoEnvio = "Enviado";
                primera.IdMensajeProveedor = idMensaje;
                db.SaveChanges();
                return primera.IdNotificacion;
            }
        }

        private Notificacion Leer(int id)
        {
            using var db = _bd.CrearContexto();
            return db.Notificaciones.AsNoTracking().First(n => n.IdNotificacion == id);
        }



        [Fact]
        public async Task Despachar_GuardaElIdDelMensajeDeMeta_YLaFechaDelEnvio()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15), telefono: "573001234567");
            using (var db = _bd.CrearContexto())
                await CrearServicio(db).ProgramarAsync(db.EventosCalendario.Find(idEvento));

            using (var db = _bd.CrearContexto())
                await CrearServicio(db).DespacharAsync(new DateTime(2026, 11, 8, 8, 30, 0));

            using var lectura = _bd.CrearContexto();
            var enviada = lectura.Notificaciones.AsNoTracking().Single(n => n.EstadoEnvio == "Enviado");
            Assert.Equal("wamid.FALSO1", enviada.IdMensajeProveedor);
            Assert.Equal(new DateTime(2026, 11, 8, 8, 30, 0), enviada.FechaEstado);
        }

        [Fact]
        public async Task ProcesarEstados_PorIdNotificacion_ActualizaElEstado()
        {
            var id = await CrearEnviadaConId("wamid.X1");

            WebhookRespuesta r;
            using (var db = _bd.CrearContexto())
                r = await Procesar(db, new EstadoMensajeProveedor { IdNotificacion = id, Estado = "Entregado" });

            Assert.Equal(1, r.Actualizadas);
            Assert.Equal(0, r.NoEncontradas);
            var n = Leer(id);
            Assert.Equal("Entregado", n.EstadoEnvio);
            Assert.Equal(Ahora, n.FechaEstado);
        }

        [Fact]
        public async Task ProcesarEstados_PorIdDeMensajeDeMeta_ActualizaElEstado_ConLaFechaDeMeta()
        {
            var id = await CrearEnviadaConId("wamid.X2");
            var fechaMeta = new DateTime(2026, 11, 8, 10, 15, 0);

            using (var db = _bd.CrearContexto())
                await Procesar(db, new EstadoMensajeProveedor { IdMensajeProveedor = "wamid.X2", Estado = "Leido", Fecha = fechaMeta });

            var n = Leer(id);
            Assert.Equal("Leido", n.EstadoEnvio);
            Assert.Equal(fechaMeta, n.FechaEstado);
        }

        [Fact]
        public async Task ProcesarEstados_AvisoAtrasado_NoRetrocedeElEstado()
        {
            var id = await CrearEnviadaConId("wamid.X3");

            using (var db = _bd.CrearContexto())
                await Procesar(db, new EstadoMensajeProveedor { IdMensajeProveedor = "wamid.X3", Estado = "Leido" });

            WebhookRespuesta r;
            using (var db = _bd.CrearContexto())
                r = await Procesar(db, new EstadoMensajeProveedor { IdMensajeProveedor = "wamid.X3", Estado = "Entregado" });

            Assert.Equal(0, r.Actualizadas);
            Assert.Equal("Leido", Leer(id).EstadoEnvio);
        }

        [Fact]
        public async Task ProcesarEstados_Fallido_GuardaElMotivo()
        {
            var id = await CrearEnviadaConId("wamid.X4");

            using (var db = _bd.CrearContexto())
                await Procesar(db, new EstadoMensajeProveedor
                {
                    IdMensajeProveedor = "wamid.X4",
                    Estado = "Fallido",
                    DetalleError = "Message undeliverable"
                });

            var n = Leer(id);
            Assert.Equal("Fallido", n.EstadoEnvio);
            Assert.Equal("Message undeliverable", n.DetalleError);
        }

        [Fact]
        public async Task ProcesarEstados_NotificacionDesconocida_SoloSeCuenta()
        {
            WebhookRespuesta r;
            using (var db = _bd.CrearContexto())
                r = await Procesar(db,
                    new EstadoMensajeProveedor { IdMensajeProveedor = "wamid.NO-EXISTE", Estado = "Entregado" },
                    new EstadoMensajeProveedor { IdNotificacion = 9999, Estado = "Entregado" });

            Assert.Equal(0, r.Actualizadas);
            Assert.Equal(2, r.NoEncontradas);
        }

        private async Task<WebhookRespuesta> Procesar(AppDbContext db, params EstadoMensajeProveedor[] avisos)
        {
            var r = await CrearServicio(db).ProcesarEstadosAsync(avisos, Ahora);
            return new WebhookRespuesta(r.Actualizadas, r.NoEncontradas);
        }

        private record WebhookRespuesta(int Actualizadas, int NoEncontradas);
    }
}
