using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface IFincaRepository
    {
        // Para GET /api/v1/fincas (todas las fincas)
        Task<IEnumerable<Finca>> GetAllAsync();

        // Para GET /api/v1/fincas?idUsuario=
        Task<IEnumerable<Finca>> GetAllByUsuarioAsync(int idUsuario);

        // Para GET /api/v1/fincas/{id}
        Task<Finca?> GetByIdAsync(int idFinca);

        // Para POST /api/v1/fincas
        Task<Finca> AddAsync(Finca finca);

        // Para PUT /api/v1/fincas/{id}
        Task UpdateAsync(Finca finca);

        // Para DELETE /api/v1/fincas/{id}
        Task DeleteAsync(int idFinca);
    }
}
