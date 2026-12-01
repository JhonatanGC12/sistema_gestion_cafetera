namespace sistema_gestion_cafetera.Core.DTOs.Responses
{
    /// <summary>
    /// Respuesta de POST /api/v1/notificaciones/despachar (202 Accepted).
    /// El contrato solo define el código y el texto "Notificaciones encoladas para envío".
    /// </summary>
    public class DespachoNotificacionesResponse
    {
        public string Mensaje { get; set; }

        /// <summary>Notificaciones que estaban vencidas y pendientes en este despacho.</summary>
        public int Encoladas { get; set; }

        /// <summary>De las encoladas, las que WhatsApp aceptó (pasan a "Enviado").</summary>
        public int Enviadas { get; set; }

        /// <summary>De las encoladas, las que no se pudieron enviar. Siguen "Pendiente" y se reintentan.</summary>
        public int Pendientes { get; set; }
    }
}
