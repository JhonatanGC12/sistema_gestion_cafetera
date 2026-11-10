using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Infrastructure.Data
{
    public class NotificacionRepository : INotificacionRepository
    {
        private readonly AppDbContext _context;

        public NotificacionRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Notificacion>> GetNotificacionesPendientesAsync(DateTime fechaActual)
        {
            // Busca notificaciones programadas para la fecha actual (o anteriores) que aún no se hayan enviado
            return await _context.Notificaciones
                .Include(n => n.Evento)
                .ThenInclude(e => e.Cultivo)
                .Where(n => n.FechaProgramada.Date <= fechaActual.Date && n.EstadoEnvio == "Pendiente")
                .ToListAsync();
        }

        public async Task<Notificacion?> GetByIdAsync(int idNotificacion)
        {
            return await _context.Notificaciones.FindAsync(idNotificacion);
        }

        public async Task UpdateEstadoAsync(int idNotificacion, string nuevoEstado)
        {
            var notificacion = await _context.Notificaciones.FindAsync(idNotificacion);
            if (notificacion != null)
            {
                notificacion.EstadoEnvio = nuevoEstado;
                await _context.SaveChangesAsync();
            }
        }
    }
}