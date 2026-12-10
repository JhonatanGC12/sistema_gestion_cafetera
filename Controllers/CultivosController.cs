using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;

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

        // GET /api/v1/fincas/{fincaId}/cultivos  (TC-CUL-001)
        [HttpGet("fincas/{fincaId:int}/cultivos")]
        [ProducesResponseType(typeof(IEnumerable<CultivoResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ListarPorFinca(int fincaId)
        {
            var resultado = await _cultivoService.ListarPorFincaAsync(fincaId);
            return resultado.Exito ? Ok(resultado.Valor) : ErrorDe(resultado);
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

            // Location apunta a GET /api/v1/cultivos/{id}.
            return CreatedAtAction(nameof(Obtener), new { id = resultado.Valor.IdCultivo }, resultado.Valor);
        }

        // GET /api/v1/cultivos/{id}  (TC-CUL-004, TC-CUL-005)
        [HttpGet("cultivos/{id:int}")]
        [ProducesResponseType(typeof(CultivoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Obtener(int id)
        {
            var resultado = await _cultivoService.ObtenerAsync(id);
            return resultado.Exito ? Ok(resultado.Valor) : ErrorDe(resultado);
        }

        // PUT /api/v1/cultivos/{id}  (TC-CUL-006, TC-CUL-007, TC-CUL-008)
        [HttpPut("cultivos/{id:int}")]
        [ProducesResponseType(typeof(CultivoResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Actualizar(int id, [FromBody] RegistrarCultivoRequest request)
        {
            var resultado = await _cultivoService.ActualizarAsync(id, request);
            return resultado.Exito ? Ok(resultado.Valor) : ErrorDe(resultado);
        }

        // DELETE /api/v1/cultivos/{id}  (TC-CUL-009, TC-CUL-010)
        [HttpDelete("cultivos/{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Eliminar(int id)
        {
            var resultado = await _cultivoService.EliminarAsync(id);
            return resultado.Exito ? NoContent() : ErrorDe(resultado);
        }
    }
}
