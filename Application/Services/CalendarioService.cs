using System.Globalization;
using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Application.Services
{
    /// <summary>
    /// Lado "lectura" del RF-02: valida las condiciones del contrato y devuelve el calendario
    /// guardado del cultivo. El CÁLCULO de fechas y cantidades (algoritmo) NO está aquí:
    /// depende del "caso de prueba maestro" del stakeholder (RNF-03) y de la definición
    /// de las reglas por parte de Datos. Ver la guía.
    /// </summary>
    public class CalendarioService : ICalendarioService
    {
        // Valor que escribe CultivoService al registrar un cultivo (MVP: solo cultivos sanos, D-02).
        public const string EstadoSano = "Sano";

        private readonly ICultivoRepository _cultivoRepository;
        private readonly ICalendarioHistorialRepository _calendarioRepository;

        public CalendarioService(
            ICultivoRepository cultivoRepository,
            ICalendarioHistorialRepository calendarioRepository)
        {
            _cultivoRepository = cultivoRepository;
            _calendarioRepository = calendarioRepository;
        }

        public async Task<Resultado<CalendarioResponse>> ObtenerAsync(int idCultivo)
        {
            // Condición del contrato: "El cultivo debe existir y estar sano" (CP-08).
            var cultivo = await _cultivoRepository.GetByIdAsync(idCultivo);
            if (cultivo == null)
                return Resultado<CalendarioResponse>.Fallo(TipoError.NoEncontrado, $"El cultivo {idCultivo} no existe.");

            if (!string.Equals(cultivo.EstadoSalud, EstadoSano, StringComparison.OrdinalIgnoreCase))
                return Resultado<CalendarioResponse>.Fallo(
                    TipoError.Validacion,
                    $"El cultivo {idCultivo} no está registrado como sano. El calendario solo aplica a cultivos sanos.");

            var eventos = await _calendarioRepository.GetCalendarioByCultivoAsync(idCultivo);

            return Resultado<CalendarioResponse>.Ok(new CalendarioResponse
            {
                Calendario = eventos
                    .OrderBy(e => e.FechaRecomendada)
                    .Select(Mapear)
                    .ToList()
            });
        }

        private static CalendarioItemResponse Mapear(EventoCalendario evento) => new CalendarioItemResponse
        {
            FechaAplicacion = evento.FechaRecomendada.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Insumo = evento.Insumo?.NombreDescripcion ?? string.Empty,
            // El contrato define "cantidad" como string: "2.5 kg" (o "2.5" si el insumo no tiene unidad).
            Cantidad = UnidadesMedida.FormatearCantidad(evento.CantidadAplicar, evento.Insumo?.UnidadMedida)
        };
    }
}