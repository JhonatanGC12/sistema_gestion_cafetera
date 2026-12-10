using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface IReglaFertilizacionRepository
    {
        /// <summary>Reglas del tipo de cultivo (sin distinguir mayúsculas), con su insumo cargado.</summary>
        Task<IReadOnlyList<ReglaFertilizacion>> GetByTipoCultivoAsync(string tipoCultivo);
    }
}
