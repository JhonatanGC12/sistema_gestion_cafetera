using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Infrastructure.Data
{
    public class CalendarioHistorialRepository : ICalendarioHistorialRepository
    {
        private readonly AppDbContext _context;

        public CalendarioHistorialRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<EventoCalendario>> GetCalendarioByCultivoAsync(int idCultivo)
        {
            return await _context.EventosCalendario
                .Include(e => e.Insumo) // Incluye datos del insumo relacionado
                .Where(e => e.IdCultivo == idCultivo)
                .OrderBy(e => e.FechaRecomendada)
                .ToListAsync();
        }

        public async Task<bool> ExisteCalendarioAsync(int idCultivo)
        {
            return await _context.EventosCalendario.AnyAsync(e => e.IdCultivo == idCultivo);
        }

        public async Task AddEventosAsync(IEnumerable<EventoCalendario> eventos)
        {
            _context.EventosCalendario.AddRange(eventos);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteCalendarioByCultivoAsync(int idCultivo)
        {
            // Borrado directo en SQL: las Notificaciones del evento caen por la FK ON DELETE CASCADE.
            await _context.EventosCalendario
                .Where(e => e.IdCultivo == idCultivo)
                .ExecuteDeleteAsync();
        }

        public async Task<IEnumerable<RegistroHistorial>> GetHistorialByCultivoAsync(int idCultivo)
        {
            return await _context.RegistrosHistorial
                .Where(r => r.IdCultivo == idCultivo)
                .ToListAsync();
        }

        public async Task<RegistroHistorial> AddHistorialAsync(RegistroHistorial registro)
        {
            _context.RegistrosHistorial.Add(registro);
            await _context.SaveChangesAsync();
            return registro;
        }
    }
}