using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Controllers
{
    [ApiController]
    [Route("api/v1/notificaciones")]
    public class NotificacionesController : ControllerBase
    {
        private readonly INotificacionService _notificacionService;

        public NotificacionesController(INotificacionService notificacionService)
        {
            _notificacionService = notificacionService;
        }

        // POST /api/v1/notificaciones/despachar
        // Endpoint interno: se invoca una semana antes y en la fecha de la aplicación (RN-03).
        // Request Body: N/A. Éxito: 202 Accepted "Notificaciones encoladas para envío".
        [HttpPost("despachar")]
        [ProducesResponseType(typeof(DespachoNotificacionesResponse), StatusCodes.Status202Accepted)]
        public async Task<IActionResult> Despachar()
        {
            var resultado = await _notificacionService.DespacharAsync(DateTime.Now);
            return Accepted(resultado);
        }

        // POST /api/v1/notificaciones/webhook-estado  ->  NO implementado a propósito.
        // El contrato dice "Request Body: N/A" y no hay dónde guardar el id del mensaje
        // de Meta para saber qué notificación actualizar. Ver la guía (pendiente de decisión).
    }
}
