using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface ICultivoService
    {
        // GET /api/v1/fincas/{fincaId}/cultivos  (404 si la finca no existe)
        Task<Resultado<IEnumerable<CultivoResponse>>> ListarPorFincaAsync(int fincaId);

        // GET /api/v1/cultivos/{id}
        Task<Resultado<CultivoResponse>> ObtenerAsync(int idCultivo);

        // POST /api/v1/fincas/{fincaId}/cultivos
        Task<Resultado<CultivoResponse>> RegistrarAsync(int fincaId, RegistrarCultivoRequest request);

        // PUT /api/v1/cultivos/{id}  (mismo cuerpo que el POST: tipoCultivo, edadMeses, fechaSiembra)
        Task<Resultado<CultivoResponse>> ActualizarAsync(int idCultivo, RegistrarCultivoRequest request);

        // DELETE /api/v1/cultivos/{id}
        Task<Resultado> EliminarAsync(int idCultivo);
    }
}
