using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Responses;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface ICalendarioService
    {
        /// <summary>
        /// GET /api/v1/cultivos/{id}/calendario.
        /// Error si el cultivo no existe (NoEncontrado) o no está sano (Validacion).
        /// </summary>
        Task<Resultado<CalendarioResponse>> ObtenerAsync(int idCultivo);
    }
}
