using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Infrastructure.Data
{
    public class CultivoRepository : ICultivoRepository
    {
        private readonly AppDbContext _context;

        public CultivoRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<CultivoLote>> GetAllByFincaAsync(int idFinca)
        {
            return await _context.Cultivos
                .Where(c => c.IdFinca == idFinca)
                .ToListAsync();
        }

        public async Task<CultivoLote?> GetByIdAsync(int idCultivo)
        {
            return await _context.Cultivos.FindAsync(idCultivo);
        }

        public async Task<CultivoLote> AddAsync(CultivoLote cultivo)
        {
            _context.Cultivos.Add(cultivo);
            await _context.SaveChangesAsync();
            return cultivo;
        }

        public async Task UpdateAsync(CultivoLote cultivo)
        {
            _context.Cultivos.Update(cultivo);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int idCultivo)
        {
            var cultivo = await _context.Cultivos.FindAsync(idCultivo);
            if (cultivo != null)
            {
                _context.Cultivos.Remove(cultivo);
                await _context.SaveChangesAsync();
            }
        }
    }
}