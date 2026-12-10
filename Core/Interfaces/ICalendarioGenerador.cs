using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    /// <summary>
    /// SDGCC-54: convierte las reglas de fertilización en el calendario GUARDADO de un cultivo
    /// y programa sus notificaciones (RN-03). Es lo que une RF-02 (calendario) con RF-03 (alertas).
    /// </summary>
    public interface ICalendarioGenerador
    {
        /// <summary>
        /// Si el cultivo es sano y aún no tiene calendario, lo calcula con las reglas de su tipo de cultivo,
        /// guarda los eventos y programa 2 notificaciones por evento. Es idempotente: si ya hay calendario no hace nada.
        /// Devuelve cuántos eventos creó.
        /// </summary>
        Task<int> AsegurarAsync(CultivoLote cultivo);

        /// <summary>
        /// Borra el calendario del cultivo (y, por cascada, sus notificaciones). Se usa cuando cambian
        /// los datos que alimentan el cálculo (tipo, edad o fecha de siembra).
        /// </summary>
        Task InvalidarAsync(int idCultivo);
    }
}
