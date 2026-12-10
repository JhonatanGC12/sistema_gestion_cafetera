using System.Globalization;
using Microsoft.Extensions.Logging;
using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Application.Services
{
    public class NotificacionService : INotificacionService
    {
        // RN-03 / CA-03: "una semana antes y en la fecha concreta".
        // (El texto de Jira SDGCC-40 dice "2 semanas"; el backlog, el contrato y CA-03 dicen 1 semana.)
        public const int DiasDeAnticipacion = 7;

        private readonly INotificacionRepository _notificacionRepository;
        private readonly IWhatsAppService _whatsAppService;
        private readonly ILogger<NotificacionService> _logger;

        public NotificacionService(
            INotificacionRepository notificacionRepository,
            IWhatsAppService whatsAppService,
            ILogger<NotificacionService> logger)
        {
            _notificacionRepository = notificacionRepository;
            _whatsAppService = whatsAppService;
            _logger = logger;
        }

        public async Task ProgramarAsync(EventoCalendario evento)
        {
            if (evento == null)
                throw new ArgumentNullException(nameof(evento));
            if (evento.IdEvento <= 0)
                throw new ArgumentException("El evento debe estar guardado antes de programar sus notificaciones.", nameof(evento));

            var fechaAplicacion = evento.FechaRecomendada.Date;

            var notificaciones = new List<Notificacion>
            {
                // 1) Una semana antes de la aplicación
                new Notificacion
                {
                    IdEvento = evento.IdEvento,
                    FechaProgramada = fechaAplicacion.AddDays(-DiasDeAnticipacion),
                    EstadoEnvio = EstadosNotificacion.Pendiente
                },
                // 2) En la fecha concreta de la aplicación
                new Notificacion
                {
                    IdEvento = evento.IdEvento,
                    FechaProgramada = fechaAplicacion,
                    EstadoEnvio = EstadosNotificacion.Pendiente
                }
            };

            await _notificacionRepository.AddRangeAsync(notificaciones);
        }

        public async Task<DespachoNotificacionesResponse> DespacharAsync(DateTime fechaActual)
        {
            // Pendientes con fecha programada <= hoy. Incluir las atrasadas permite entregar
            // las alertas cuando el sistema o el celular recuperan la señal (RNF-01).
            var pendientes = (await _notificacionRepository.GetNotificacionesPendientesAsync(fechaActual)).ToList();

            // CP-10: evidencia "log de encolado".
            _logger.LogInformation(
                "Despacho de notificaciones: {Cantidad} notificacion(es) encolada(s) para envio (fecha {Fecha:yyyy-MM-dd}).",
                pendientes.Count, fechaActual);

            var enviadas = 0;
            var noEnviadas = 0;

            foreach (var notificacion in pendientes)
            {
                var telefono = notificacion.Evento?.Cultivo?.Finca?.Usuario?.TelefonoContacto;
                if (string.IsNullOrWhiteSpace(telefono))
                {
                    _logger.LogWarning(
                        "Notificacion {IdNotificacion} no enviada: el usuario no tiene telefono de contacto.",
                        notificacion.IdNotificacion);
                    noEnviadas++;
                    continue;
                }

                string idMensaje = null;
                try
                {
                    var mensaje = ConstruirMensaje(notificacion.Evento, fechaActual);
                    idMensaje = await _whatsAppService.EnviarMensajeTextoConIdAsync(telefono, mensaje);
                }
                catch (Exception ex)
                {
                    // WhatsAppService lanza excepción cuando Meta rechaza el mensaje o no hay red.
                    _logger.LogError(ex,
                        "Notificacion {IdNotificacion} no enviada: fallo al invocar WhatsApp.",
                        notificacion.IdNotificacion);
                }

                if (idMensaje == null)
                {
                    // Se queda "Pendiente": el siguiente despacho la reintenta.
                    noEnviadas++;
                    continue;
                }

                // Se guarda el id que asignó Meta: el webhook-estado lo usa para ubicar la notificación.
                await _notificacionRepository.MarcarEnviadaAsync(notificacion.IdNotificacion, idMensaje, fechaActual);
                enviadas++;
            }

            _logger.LogInformation(
                "Despacho de notificaciones terminado: {Enviadas} enviada(s), {NoEnviadas} pendiente(s).",
                enviadas, noEnviadas);

            return new DespachoNotificacionesResponse
            {
                Mensaje = "Notificaciones encoladas para envío",
                Encoladas = pendientes.Count,
                Enviadas = enviadas,
                Pendientes = noEnviadas
            };
        }

        public async Task<WebhookEstadoResponse> ProcesarEstadosAsync(
            IEnumerable<EstadoMensajeProveedor> estados, DateTime ahora)
        {
            var actualizadas = 0;
            var noEncontradas = 0;

            foreach (var aviso in estados ?? Enumerable.Empty<EstadoMensajeProveedor>())
            {
                var notificacion = aviso.IdNotificacion.HasValue
                    ? await _notificacionRepository.GetByIdAsync(aviso.IdNotificacion.Value)
                    : await _notificacionRepository.GetByIdMensajeProveedorAsync(aviso.IdMensajeProveedor);

                if (notificacion == null)
                {
                    _logger.LogWarning(
                        "Webhook de estado: no hay notificacion para el aviso (id notificacion {IdNotificacion}, id mensaje {IdMensaje}).",
                        aviso.IdNotificacion, aviso.IdMensajeProveedor);
                    noEncontradas++;
                    continue;
                }

                if (!EstadosNotificacion.PuedeCambiar(notificacion.EstadoEnvio, aviso.Estado))
                    continue; // aviso repetido o atrasado: no retrocede el estado

                notificacion.EstadoEnvio = aviso.Estado;
                notificacion.FechaEstado = aviso.Fecha ?? ahora;
                notificacion.DetalleError = aviso.Estado == EstadosNotificacion.Fallido ? aviso.DetalleError : null;

                await _notificacionRepository.UpdateAsync(notificacion);
                actualizadas++;
            }

            return new WebhookEstadoResponse
            {
                Mensaje = "Estado de notificación actualizado",
                Actualizadas = actualizadas,
                NoEncontradas = noEncontradas
            };
        }

        /// <summary>
        /// Texto del recordatorio, armado solo con datos del evento (fecha, insumo y cantidad).
        /// El redactado es una propuesta: se puede cambiar aquí sin tocar el resto del flujo.
        /// </summary>
        private static string ConstruirMensaje(EventoCalendario evento, DateTime fechaActual)
        {
            var fecha = evento.FechaRecomendada.Date;
            var fechaTexto = fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            var dias = (fecha - fechaActual.Date).Days;
            var insumo = string.IsNullOrWhiteSpace(evento.Insumo?.NombreDescripcion)
                ? "un insumo"
                : evento.Insumo.NombreDescripcion;
            var cantidad = evento.CantidadAplicar.ToString("0.##", CultureInfo.InvariantCulture);

            if (dias > 0)
            {
                var unidadDias = dias == 1 ? "día" : "días";
                return $"Recordatorio: en {dias} {unidadDias} ({fechaTexto}) corresponde aplicar {insumo}. Cantidad: {cantidad}.";
            }

            if (dias == 0)
            {
                return $"Recordatorio: hoy ({fechaTexto}) corresponde aplicar {insumo}. Cantidad: {cantidad}.";
            }

            return $"Recordatorio: la aplicación de {insumo} estaba programada para el {fechaTexto}. Cantidad: {cantidad}.";
        }
    }
}
