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