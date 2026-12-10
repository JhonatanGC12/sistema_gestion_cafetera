using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface INotificacionService
    {
        /// <summary>
        /// RN-03: crea las dos notificaciones de un evento del calendario
        /// (una semana antes y el día de la aplicación), ambas en estado "Pendiente".
        /// El evento debe estar ya guardado (IdEvento > 0).
        /// </summary>
        Task ProgramarAsync(EventoCalendario evento);

        /// <summary>
        /// POST /api/v1/notificaciones/despachar: envía por WhatsApp las notificaciones
        /// pendientes cuya fecha programada ya llegó (o ya pasó) y las marca como "Enviado".
        /// </summary>
        Task<DespachoNotificacionesResponse> DespacharAsync(DateTime fechaActual);

        /// <summary>
        /// POST /api/v1/notificaciones/webhook-estado: aplica los avisos de estado del proveedor
        /// (Enviado, Entregado, Leido, Fallido). Un estado solo se aplica si avanza
        /// (ver EstadosNotificacion.PuedeCambiar); los avisos desconocidos solo se cuentan.
        /// </summary>
        Task<WebhookEstadoResponse> ProcesarEstadosAsync(IEnumerable<EstadoMensajeProveedor> estados, DateTime ahora);
    }
}
