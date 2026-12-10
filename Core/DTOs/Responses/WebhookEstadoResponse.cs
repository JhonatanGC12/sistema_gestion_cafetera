namespace sistema_gestion_cafetera.Core.DTOs.Responses
{
    /// <summary>Respuesta de POST /api/v1/notificaciones/webhook-estado (200 OK).</summary>
    public class WebhookEstadoResponse
    {
        public string Mensaje { get; set; }

        /// <summary>Notificaciones cuyo estado cambió.</summary>
        public int Actualizadas { get; set; }

        /// <summary>Avisos que no correspondían a ninguna notificación conocida.</summary>
        public int NoEncontradas { get; set; }
    }
}
