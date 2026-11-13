using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Controllers
{
    [ApiController]
    [Route("api/v1/cultivos/{id:int}/historial")]
    public class HistorialController : ControllerBase
    {
        private readonly IHistorialService _historialService;

        public HistorialController(IHistorialService historialService)
        {
            _historialService = historialService;
        }

        // GET /api/v1/cultivos/{id}/historial
        [HttpGet]
        [ProducesResponseType(typeof(HistorialResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Obtener(int id)
        {
            var historial = await _historialService.ObtenerAsync(id);
            if (historial == null)
                return NotFound(new { mensaje = $"El cultivo {id} no existe." });

            return Ok(historial);
        }

        // POST /api/v1/cultivos/{id}/historial
        // [ApiController] responde 400 automáticamente si el registro no cumple el formato.
        [HttpPost]
        [ProducesResponseType(typeof(HistorialRegistroResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Registrar(int id, [FromBody] RegistrarHistorialRequest request)
        {
            var creado = await _historialService.RegistrarAsync(id, request);
            if (creado == null)
                return NotFound(new { mensaje = $"El cultivo {id} no existe." });

            return Created($"/api/v1/cultivos/{id}/historial", creado);
        }
    }
}
