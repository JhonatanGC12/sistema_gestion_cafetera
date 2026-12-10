using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Infrastructure.Data
{
    public class ReglaFertilizacionRepository : IReglaFertilizacionRepository
    {
        private readonly AppDbContext _context;

        public ReglaFertilizacionRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<ReglaFertilizacion>> GetByTipoCultivoAsync(string tipoCultivo)
        {
            if (string.IsNullOrWhiteSpace(tipoCultivo))
                return new List<ReglaFertilizacion>();

            var buscado = tipoCultivo.Trim().ToLower();

            // ToLower() se traduce a SQL (LOWER) y evita traer toda la tabla a memoria.
            return await _context.ReglasFertilizacion
                .Include(r => r.Insumo)
                .Where(r => r.TipoCultivo.ToLower() == buscado)
                .OrderBy(r => r.DiasDesdeSiembra)
                .ThenBy(r => r.IdRegla)
                .ToListAsync();
        }
    }
}
