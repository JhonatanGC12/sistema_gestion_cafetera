using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Application.Services
{
    public class CultivoService : ICultivoService
    {
        private readonly ICultivoRepository _cultivoRepository;
        private readonly IFincaRepository _fincaRepository;

        public CultivoService(ICultivoRepository cultivoRepository, IFincaRepository fincaRepository)
        {
            _cultivoRepository = cultivoRepository;
            _fincaRepository = fincaRepository;
        }

        public async Task<Resultado<CultivoResponse>> RegistrarAsync(int fincaId, RegistrarCultivoRequest request)
        {
            // FK Cultivos.IdFinca -> Fincas.IdFinca: la finca debe existir.
            // Sin esta validación SQLite lanza "FOREIGN KEY constraint failed" (500).
            var finca = await _fincaRepository.GetByIdAsync(fincaId);
            if (finca == null)
                return Resultado<CultivoResponse>.Fallo(TipoError.NoEncontrado, $"La finca {fincaId} no existe.");

            var nuevoCultivo = new CultivoLote
            {
                IdFinca = fincaId,
                TipoCultivo = request.TipoCultivo.Trim(),
                EdadCultivo = request.EdadMeses.Value,
                FechaSiembra = request.FechaSiembra.Value,
                EstadoSalud = "Sano" // MVP: solo cultivos sanos (D-02)
            };

            var creado = await _cultivoRepository.AddAsync(nuevoCultivo);
            return Resultado<CultivoResponse>.Ok(Mapear(creado));
        }

        private static CultivoResponse Mapear(CultivoLote c) => new CultivoResponse
        {
            IdCultivo = c.IdCultivo,
            IdFinca = c.IdFinca,
            TipoCultivo = c.TipoCultivo,
            EdadMeses = c.EdadCultivo,
            FechaSiembra = c.FechaSiembra,
            EstadoSalud = c.EstadoSalud
        };
    }
}
