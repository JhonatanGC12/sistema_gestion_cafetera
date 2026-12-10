using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Infrastructure.Data
{
    public class FincaRepository : IFincaRepository
    {
        private readonly AppDbContext _context;

        public FincaRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Finca>> GetAllAsync()
        {
            return await _context.Fincas
                .OrderBy(f => f.IdFinca)
                .ToListAsync();
        }

        public async Task<IEnumerable<Finca>> GetAllByUsuarioAsync(int idUsuario)
        {
            return await _context.Fincas
                .Where(f => f.IdUsuario == idUsuario)
                .OrderBy(f => f.IdFinca)
                .ToListAsync();
        }

        public async Task<Finca?> GetByIdAsync(int idFinca)
        {
            return await _context.Fincas.FindAsync(idFinca);
        }

        public async Task<Finca> AddAsync(Finca finca)
        {
            _context.Fincas.Add(finca);
            await _context.SaveChangesAsync();
            return finca;
        }

        public async Task UpdateAsync(Finca finca)
        {
            _context.Fincas.Update(finca);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int idFinca)
        {
            var finca = await _context.Fincas.FindAsync(idFinca);
            if (finca != null)
            {
                _context.Fincas.Remove(finca);
                await _context.SaveChangesAsync();
            }
        }
    }
}