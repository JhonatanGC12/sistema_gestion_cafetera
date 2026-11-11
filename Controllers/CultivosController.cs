using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.Interfaces;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.DTOs.Requests;

namespace sistema_gestion_cafetera.Controllers
{
    [ApiController]
    [Route("api/v1/fincas/{fincaId}/cultivos")]
    public class CultivosController : ControllerBase
    {
        private readonly ICultivoRepository _cultivoRepository;

        public CultivosController(ICultivoRepository cultivoRepository)
        {
            _cultivoRepository = cultivoRepository;
        }

        [HttpPost]
        public async Task<IActionResult> RegistrarCultivo(int fincaId, [FromBody] RegistrarCultivoRequest request)
        {
            var nuevoCultivo = new CultivoLote
            {
                IdFinca = fincaId,
                TipoCultivo = request.TipoCultivo,
                EdadCultivo = request.EdadMeses.Value,
                FechaSiembra = request.FechaSiembra.Value,
                EstadoSalud = "Sano"
            };

            await _cultivoRepository.AddAsync(nuevoCultivo);

            return Created(string.Empty, new { mensaje = "Cultivo registrado con éxito" });
        }
    }
}