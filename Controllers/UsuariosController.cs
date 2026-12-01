using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Controllers
{
    [ApiController]
    [Route("api/v1/usuarios")]
    public class UsuariosController : BaseApiController
    {
        private readonly IUsuarioService _usuarioService;

        public UsuariosController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        // GET /api/v1/usuarios
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<UsuarioResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Listar()
        {
            return Ok(await _usuarioService.ListarAsync());
        }

        // GET /api/v1/usuarios/{id}
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Obtener(int id)
        {
            var resultado = await _usuarioService.ObtenerAsync(id);
            return resultado.Exito ? Ok(resultado.Valor) : ErrorDe(resultado);
        }

        // POST /api/v1/usuarios
        [HttpPost]
        [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Crear([FromBody] UsuarioRequest request)
        {
            var resultado = await _usuarioService.CrearAsync(request);
            if (!resultado.Exito) return ErrorDe(resultado);

            return CreatedAtAction(nameof(Obtener), new { id = resultado.Valor.IdUsuario }, resultado.Valor);
        }

        // PUT /api/v1/usuarios/{id}
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(UsuarioResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Actualizar(int id, [FromBody] UsuarioRequest request)
        {
            var resultado = await _usuarioService.ActualizarAsync(id, request);
            return resultado.Exito ? Ok(resultado.Valor) : ErrorDe(resultado);
        }
    }
}
