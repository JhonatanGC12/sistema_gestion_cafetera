using Microsoft.Extensions.Logging;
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
        private readonly ICalendarioGenerador _calendarioGenerador;
        private readonly ILogger<CultivoService> _logger;

        public CultivoService(
            ICultivoRepository cultivoRepository,
            IFincaRepository fincaRepository,
            ICalendarioGenerador calendarioGenerador,
            ILogger<CultivoService> logger)
        {
            _cultivoRepository = cultivoRepository;
            _fincaRepository = fincaRepository;
            _calendarioGenerador = calendarioGenerador;
            _logger = logger;
        }

        public async Task<Resultado<IEnumerable<CultivoResponse>>> ListarPorFincaAsync(int fincaId)
        {
            // Condición del contrato: "La finca debe existir".
            if (await _fincaRepository.GetByIdAsync(fincaId) == null)
                return Resultado<IEnumerable<CultivoResponse>>.Fallo(TipoError.NoEncontrado, $"La finca {fincaId} no existe.");

            var cultivos = await _cultivoRepository.GetAllByFincaAsync(fincaId);
            return Resultado<IEnumerable<CultivoResponse>>.Ok(
                cultivos.OrderBy(c => c.IdCultivo).Select(Mapear).ToList());
        }

        public async Task<Resultado<CultivoResponse>> ObtenerAsync(int idCultivo)
        {
            var cultivo = await _cultivoRepository.GetByIdAsync(idCultivo);
            if (cultivo == null)
                return Resultado<CultivoResponse>.Fallo(TipoError.NoEncontrado, $"El cultivo {idCultivo} no existe.");

            return Resultado<CultivoResponse>.Ok(Mapear(cultivo));
        }

        public async Task<Resultado<CultivoResponse>> ActualizarAsync(int idCultivo, RegistrarCultivoRequest request)
        {
            var cultivo = await _cultivoRepository.GetByIdAsync(idCultivo);
            if (cultivo == null)
                return Resultado<CultivoResponse>.Fallo(TipoError.NoEncontrado, $"El cultivo {idCultivo} no existe.");

            // Si cambia algo que alimenta el cálculo, el calendario guardado ya no es válido.
            var nuevoTipo = request.TipoCultivo.Trim();
            var cambioElCalculo =
                !string.Equals(cultivo.TipoCultivo, nuevoTipo, StringComparison.OrdinalIgnoreCase)
                || cultivo.EdadCultivo != request.EdadMeses.Value
                || cultivo.FechaSiembra.Date != request.FechaSiembra.Value.Date;

            cultivo.TipoCultivo = nuevoTipo;
            cultivo.EdadCultivo = request.EdadMeses.Value;
            cultivo.FechaSiembra = request.FechaSiembra.Value;
            await _cultivoRepository.UpdateAsync(cultivo);

            if (cambioElCalculo)
            {
                await GenerarCalendarioSinFallarAsync(cultivo, regenerar: true);
            }

            return Resultado<CultivoResponse>.Ok(Mapear(cultivo));
        }

        public async Task<Resultado> EliminarAsync(int idCultivo)
        {
            if (await _cultivoRepository.GetByIdAsync(idCultivo) == null)
                return Resultado.Fallo(TipoError.NoEncontrado, $"El cultivo {idCultivo} no existe.");

            // La FK es ON DELETE CASCADE: también se borran sus eventos de calendario, notificaciones e historial.
            await _cultivoRepository.DeleteAsync(idCultivo);
            return Resultado.Ok();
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
                EstadoSalud = EstadosSalud.Sano // MVP: solo cultivos sanos (D-02)
            };

            var creado = await _cultivoRepository.AddAsync(nuevoCultivo);

            // RF-02/RF-03: al registrar el cultivo queda calculado su calendario y programadas sus alertas.
            // (Si no se hiciera aquí, nadie recibiría avisos hasta que alguien consulte el calendario.)
            await GenerarCalendarioSinFallarAsync(creado, regenerar: false);

            return Resultado<CultivoResponse>.Ok(Mapear(creado));
        }

        /// <summary>
        /// El cultivo YA quedó guardado; un fallo al calcular su calendario no debe hacer fallar el registro.
        /// Se registra el error y GET /calendario lo reintenta (generación perezosa).
        /// </summary>
        private async Task GenerarCalendarioSinFallarAsync(CultivoLote cultivo, bool regenerar)
        {
            try
            {
                if (regenerar)
                    await _calendarioGenerador.InvalidarAsync(cultivo.IdCultivo);

                await _calendarioGenerador.AsegurarAsync(cultivo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo generar el calendario del cultivo {IdCultivo}.", cultivo.IdCultivo);
            }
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
