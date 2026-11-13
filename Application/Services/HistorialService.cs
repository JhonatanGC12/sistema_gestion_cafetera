using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Application.Services
{
    public class HistorialService : IHistorialService
    {
        private readonly ICalendarioHistorialRepository _historialRepository;
        private readonly ICultivoRepository _cultivoRepository;

        public HistorialService(
            ICalendarioHistorialRepository historialRepository,
            ICultivoRepository cultivoRepository)
        {
            _historialRepository = historialRepository;
            _cultivoRepository = cultivoRepository;
        }

        public async Task<HistorialResponse> ObtenerAsync(int idCultivo)
        {
            // Condición del contrato: "El cultivo debe existir".
            if (await _cultivoRepository.GetByIdAsync(idCultivo) == null)
                return null;

            var registros = await _historialRepository.GetHistorialByCultivoAsync(idCultivo);

            return new HistorialResponse
            {
                // La tabla no tiene fecha de registro: el orden de inserción (IdHistorial)
                // es el único orden cronológico confiable.
                Historial = registros
                    .OrderBy(r => r.IdHistorial)
                    .Select(r => r.DescripcionTexto)
                    .ToList()
            };
        }

        public async Task<HistorialRegistroResponse> RegistrarAsync(int idCultivo, RegistrarHistorialRequest request)
        {
            // Condición del contrato: "El cultivo debe existir".
            // También evita la violación de la FK RegistrosHistorial.IdCultivo -> Cultivos.
            if (await _cultivoRepository.GetByIdAsync(idCultivo) == null)
                return null;

            var texto = request.Registro.Trim();

            await _historialRepository.AddHistorialAsync(new RegistroHistorial
            {
                IdCultivo = idCultivo,
                DescripcionTexto = texto
            });

            return new HistorialRegistroResponse
            {
                Mensaje = "Registro añadido con éxito",
                Registro = texto
            };
        }
    }
}
