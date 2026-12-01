using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface IHistorialService
    {
        /// <summary>GET /api/v1/cultivos/{id}/historial. Devuelve null si el cultivo no existe.</summary>
        Task<HistorialResponse> ObtenerAsync(int idCultivo);

        /// <summary>POST /api/v1/cultivos/{id}/historial. Devuelve null si el cultivo no existe.</summary>
        Task<HistorialRegistroResponse> RegistrarAsync(int idCultivo, RegistrarHistorialRequest request);
    }
}
