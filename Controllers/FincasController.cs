using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Controllers
{
    [ApiController]
    [Route("api/v1/fincas")]
    public class FincasController : BaseApiController
    {
        private readonly IFincaService _fincaService;

        public FincasController(IFincaService fincaService)
        {
            _fincaService = fincaService;
        }

        // GET /api/v1/fincas            -> todas las fincas (TC-FIN-001: el contrato no pide parámetros)
        // GET /api/v1/fincas?idUsuario=1 -> solo las de ese usuario.
        // Sin autenticación no hay "usuario actual", por eso el filtro llega por query string.
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<FincaResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Listar(
            [FromQuery, Range(1, int.MaxValue, ErrorMessage = "El idUsuario debe ser un número positivo.")] int? idUsuario)
        {
            return Ok(await _fincaService.ListarAsync(idUsuario));
        }

        // GET /api/v1/fincas/{id}
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(FincaResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Obtener(int id)
        {
            var resultado = await _fincaService.ObtenerAsync(id);
            return resultado.Exito ? Ok(resultado.Valor) : ErrorDe(resultado);
        }

        // POST /api/v1/fincas
        [HttpPost]
        [ProducesResponseType(typeof(FincaResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Crear([FromBody] FincaRequest request)
        {
            var resultado = await _fincaService.CrearAsync(request);
            if (!resultado.Exito) return ErrorDe(resultado);

            return CreatedAtAction(nameof(Obtener), new { id = resultado.Valor.IdFinca }, resultado.Valor);
        }

        // PUT /api/v1/fincas/{id}
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(FincaResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Actualizar(int id, [FromBody] FincaRequest request)
        {
            var resultado = await _fincaService.ActualizarAsync(id, request);
            return resultado.Exito ? Ok(resultado.Valor) : ErrorDe(resultado);
        }

        // DELETE /api/v1/fincas/{id}
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Eliminar(int id)
        {
            var resultado = await _fincaService.EliminarAsync(id);
            return resultado.Exito ? NoContent() : ErrorDe(resultado);
        }
    }
}
