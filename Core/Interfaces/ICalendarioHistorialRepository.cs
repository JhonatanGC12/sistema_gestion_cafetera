using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface ICalendarioHistorialRepository
    {
        // Para GET /api/v1/cultivos/{id}/calendario (Fechas recomendadas)
        Task<IEnumerable<EventoCalendario>> GetCalendarioByCultivoAsync(int idCultivo);

        // Para GET /api/v1/cultivos/{id}/historial (Lista simple en texto)
        Task<IEnumerable<RegistroHistorial>> GetHistorialByCultivoAsync(int idCultivo);

        // Para POST /api/v1/cultivos/{id}/historial
        Task<RegistroHistorial> AddHistorialAsync(RegistroHistorial registro);
    }
}
