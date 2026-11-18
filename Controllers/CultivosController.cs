using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;
using sistema_gestion_cafetera.Application.Services;

namespace sistema_gestion_cafetera.Controllers
{
    [ApiController]
    // El contrato mezcla /fincas/{fincaId}/cultivos y /cultivos/{id}, por eso la ruta
    // completa va en cada acción y no en la clase.
    [Route("api/v1")]
    public class CultivosController : BaseApiController
    {
        private readonly ICultivoService _cultivoService;

        public CultivosController(ICultivoService cultivoService)
        {
            _cultivoService = cultivoService;
        }

        // POST /api/v1/fincas/{fincaId}/cultivos
        // [ApiController] responde 400 solo si el DTO no cumple las validaciones (CA-01).
        [HttpPost("fincas/{fincaId:int}/cultivos")]
        [ProducesResponseType(typeof(CultivoResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RegistrarCultivo(int fincaId, [FromBody] RegistrarCultivoRequest request)
        {
            var resultado = await _cultivoService.RegistrarAsync(fincaId, request);
            if (!resultado.Exito) return ErrorDe(resultado);

            // Location apunta a GET /api/v1/cultivos/{id} (contrato), que va en otra tarea.
            return Created($"/api/v1/cultivos/{resultado.Valor.IdCultivo}", resultado.Valor);
        }
    }
}
