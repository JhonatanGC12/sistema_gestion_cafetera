using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface ICultivoRepository
    {
        // Para GET /api/v1/fincas/{fincald}/cultivos
        Task<IEnumerable<CultivoLote>> GetAllByFincaAsync(int idFinca);

        // Para GET /api/v1/cultivos/{id}
        Task<CultivoLote?> GetByIdAsync(int idCultivo);

        // Para POST /api/v1/fincas/{fincald}/cultivos
        Task<CultivoLote> AddAsync(CultivoLote cultivo);

        // Para PUT /api/v1/cultivos/{id}
        Task UpdateAsync(CultivoLote cultivo);

        // Para DELETE /api/v1/cultivos/{id}
        Task DeleteAsync(int idCultivo);
    }
}
