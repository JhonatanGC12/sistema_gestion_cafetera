using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Core.Common;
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
            // Busca notificaciones programadas para la fecha actual (o anteriores) que aún no se hayan enviado.
            // Carga Evento -> Cultivo -> Finca -> Usuario (telefono de contacto) y Evento -> Insumo (texto del mensaje).
            return await _context.Notificaciones
                .Include(n => n.Evento)
                    .ThenInclude(e => e.Cultivo)
                        .ThenInclude(c => c.Finca)
                            .ThenInclude(f => f.Usuario)
                .Include(n => n.Evento)
                    .ThenInclude(e => e.Insumo)
                .Where(n => n.FechaProgramada.Date <= fechaActual.Date && n.EstadoEnvio == EstadosNotificacion.Pendiente)
                .ToListAsync();
        }

        public async Task<Notificacion?> GetByIdAsync(int idNotificacion)
        {
            return await _context.Notificaciones.FindAsync(idNotificacion);
        }

        public async Task<Notificacion?> GetByIdMensajeProveedorAsync(string idMensajeProveedor)
        {
            if (string.IsNullOrWhiteSpace(idMensajeProveedor))
                return null;

            return await _context.Notificaciones
                .FirstOrDefaultAsync(n => n.IdMensajeProveedor == idMensajeProveedor);
        }

        public async Task MarcarEnviadaAsync(int idNotificacion, string idMensajeProveedor, DateTime fecha)
        {
            var notificacion = await _context.Notificaciones.FindAsync(idNotificacion);
            if (notificacion == null) return;

            notificacion.EstadoEnvio = EstadosNotificacion.Enviado;
            notificacion.IdMensajeProveedor = string.IsNullOrWhiteSpace(idMensajeProveedor) ? null : idMensajeProveedor;
            notificacion.FechaEstado = fecha;
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Notificacion notificacion)
        {
            _context.Notificaciones.Update(notificacion);
            await _context.SaveChangesAsync();
        }

        public async Task AddRangeAsync(IEnumerable<Notificacion> notificaciones)
        {
            _context.Notificaciones.AddRange(notificaciones);
            await _context.SaveChangesAsync();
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