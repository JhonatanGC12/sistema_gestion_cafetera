using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Controllers
{
    [ApiController]
    [Route("api/v1/cultivos/{id:int}/calendario")]
    public class CalendarioController : BaseApiController
    {
        private readonly ICalendarioService _calendarioService;

        public CalendarioController(ICalendarioService calendarioService)
        {
            _calendarioService = calendarioService;
        }

        // GET /api/v1/cultivos/{id}/calendario
        // Request Body: N/A. 200 con las fechas recomendadas (sin precios ni presupuesto).
        // CP-08: 404 si el cultivo no existe, 400 si no está sano.
        [HttpGet]
        [ProducesResponseType(typeof(CalendarioResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Obtener(int id)
        {
            var resultado = await _calendarioService.ObtenerAsync(id);
            return resultado.Exito ? Ok(resultado.Valor) : ErrorDe(resultado);
        }
    }
}
