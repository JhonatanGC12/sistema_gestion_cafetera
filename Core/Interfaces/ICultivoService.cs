using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface ICultivoService
    {
        // POST /api/v1/fincas/{fincaId}/cultivos
        Task<Resultado<CultivoResponse>> RegistrarAsync(int fincaId, RegistrarCultivoRequest request);
    }
}
