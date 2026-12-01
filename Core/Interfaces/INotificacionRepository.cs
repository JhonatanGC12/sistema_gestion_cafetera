using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface INotificacionRepository
    {
        // Para POST /api/v1/notificaciones/despachar (Buscar notificaciones pendientes)
        Task<IEnumerable<Notificacion>> GetNotificacionesPendientesAsync(DateTime fechaActual);

        // Para actualizar estado tras envío o recepción del webhook
        Task UpdateEstadoAsync(int idNotificacion, string nuevoEstado);

        Task<Notificacion?> GetByIdAsync(int idNotificacion);

        // Para programar las notificaciones de un evento (RN-03: una semana antes y el dia de la aplicacion)
        Task AddRangeAsync(IEnumerable<Notificacion> notificaciones);
    }
}
