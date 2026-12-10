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
        private readonly TimeProvider _reloj;

        public NotificacionesController(INotificacionService notificacionService, TimeProvider reloj)
        {
            _notificacionService = notificacionService;
            _reloj = reloj;
        }

        // POST /api/v1/notificaciones/despachar
        // Endpoint interno: se invoca una semana antes y en la fecha de la aplicación (RN-03).
        // Request Body: N/A. Éxito: 202 Accepted "Notificaciones encoladas para envío".
        [HttpPost("despachar")]
        [ProducesResponseType(typeof(DespachoNotificacionesResponse), StatusCodes.Status202Accepted)]
        public async Task<IActionResult> Despachar()
        {
            var resultado = await _notificacionService.DespacharAsync(_reloj.GetLocalNow().DateTime);
            return Accepted(resultado);
        }

        // POST /api/v1/notificaciones/webhook-estado -> ver WebhookEstadoController.
    }
}
