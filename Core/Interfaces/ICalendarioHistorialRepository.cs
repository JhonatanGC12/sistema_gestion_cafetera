using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface ICalendarioHistorialRepository
    {
        // Para GET /api/v1/cultivos/{id}/calendario (Fechas recomendadas)
        Task<IEnumerable<EventoCalendario>> GetCalendarioByCultivoAsync(int idCultivo);

        // SDGCC-54: ¿el cultivo ya tiene calendario guardado?
        Task<bool> ExisteCalendarioAsync(int idCultivo);

        // SDGCC-54: guarda los eventos calculados (al volver, cada evento ya tiene su IdEvento)
        Task AddEventosAsync(IEnumerable<EventoCalendario> eventos);

        // SDGCC-54: borra el calendario del cultivo; las notificaciones caen por ON DELETE CASCADE
        Task DeleteCalendarioByCultivoAsync(int idCultivo);

        // Para GET /api/v1/cultivos/{id}/historial (Lista simple en texto)
        Task<IEnumerable<RegistroHistorial>> GetHistorialByCultivoAsync(int idCultivo);

        // Para POST /api/v1/cultivos/{id}/historial
        Task<RegistroHistorial> AddHistorialAsync(RegistroHistorial registro);
    }
}
