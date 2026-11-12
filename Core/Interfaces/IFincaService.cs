using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface IFincaService
    {
        // GET /api/v1/fincas?idUsuario=
        Task<IEnumerable<FincaResponse>> ListarPorUsuarioAsync(int idUsuario);

        // GET /api/v1/fincas/{id}
        Task<Resultado<FincaResponse>> ObtenerAsync(int idFinca);

        // POST /api/v1/fincas
        Task<Resultado<FincaResponse>> CrearAsync(FincaRequest request);

        // PUT /api/v1/fincas/{id}
        Task<Resultado<FincaResponse>> ActualizarAsync(int idFinca, FincaRequest request);

        // DELETE /api/v1/fincas/{id}
        Task<Resultado> EliminarAsync(int idFinca);
    }
}
