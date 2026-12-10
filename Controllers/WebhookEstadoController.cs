using System.Text;
using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;
using sistema_gestion_cafetera.Infrastructure.External;

namespace sistema_gestion_cafetera.Controllers
{
    /// <summary>
    /// Endpoint que consume el proveedor de mensajería (Meta). Va en su propio controller
    /// (misma ruta base que NotificacionesController) para no mezclar el disparo interno
    /// "despachar" con las llamadas externas.
    /// </summary>
    [ApiController]
    [Route("api/v1/notificaciones/webhook-estado")]
    public class WebhookEstadoController : BaseApiController
    {
        private readonly INotificacionService _notificacionService;
        private readonly IWhatsAppService _whatsAppService;
        private readonly IConfiguration _configuration;
        private readonly TimeProvider _reloj;

        public WebhookEstadoController(
            INotificacionService notificacionService,
            IWhatsAppService whatsAppService,
            IConfiguration configuration,
            TimeProvider reloj)
        {
            _notificacionService = notificacionService;
            _whatsAppService = whatsAppService;
            _configuration = configuration;
            _reloj = reloj;
        }

        // GET /api/v1/notificaciones/webhook-estado?hub.mode=subscribe&hub.verify_token=...&hub.challenge=...
        // Verificación que hace Meta al registrar el webhook: si el token coincide con
        // WhatsApp:WebhookVerifyToken hay que devolver el "challenge" tal cual (texto plano).
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public IActionResult Verificar(
            [FromQuery(Name = "hub.mode")] string modo,
            [FromQuery(Name = "hub.verify_token")] string token,
            [FromQuery(Name = "hub.challenge")] string desafio)
        {
            if (!_whatsAppService.VerificarTokenWebhook(modo, token))
                return StatusCode(StatusCodes.Status403Forbidden, new { mensaje = "Token de verificación inválido." });

            return Content(desafio ?? string.Empty, "text/plain");
        }

        // POST /api/v1/notificaciones/webhook-estado
        // Acepta el payload de Meta (statuses) y el formato simple de la Matriz TC-NOT-002
        // { "idNotificacion": "123", "estado": "Entregado" }. Sin cuerpo -> 200 (contrato: Body N/A).
        [HttpPost]
        [ProducesResponseType(typeof(WebhookEstadoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RecibirEstado()
        {
            string cuerpo;
            using (var lector = new StreamReader(Request.Body, Encoding.UTF8))
                cuerpo = await lector.ReadToEndAsync();

            // Solo si hay App Secret configurado (producción): exige la firma de Meta.
            var appSecret = _configuration["WhatsApp:AppSecret"];
            if (!string.IsNullOrWhiteSpace(appSecret)
                && !WebhookFirma.EsValida(appSecret, cuerpo, Request.Headers[WebhookFirma.Cabecera].ToString()))
            {
                return Unauthorized(new { mensaje = "Firma del webhook inválida." });
            }

            var analisis = WebhookEstadoParser.Analizar(cuerpo);

            if (analisis.Formato == FormatoWebhook.Invalido)
                return BadRequest(new { mensaje = analisis.Error });

            var resultado = await _notificacionService.ProcesarEstadosAsync(analisis.Estados, _reloj.GetLocalNow().DateTime);

            // Formato simple = lo llama una persona/prueba: un id inexistente es un error 404.
            // Meta: siempre 200, si no reintenta el aviso indefinidamente.
            if (analisis.Formato == FormatoWebhook.Simple && resultado.NoEncontradas > 0)
                return NotFound(new { mensaje = "La notificación no existe." });

            return Ok(resultado);
        }
    }
}
