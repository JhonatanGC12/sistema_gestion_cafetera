namespace sistema_gestion_cafetera.Core.DTOs.Responses
{
    /// <summary>
    /// Respuesta del cultivo. Se usa en lugar de devolver la entidad CultivoLote,
    /// porque la entidad tiene navegaciones (Finca -> Cultivos -> ...) que generan
    /// ciclos al serializar a JSON.
    /// </summary>
    public class CultivoResponse
    {
        public int IdCultivo { get; set; }
        public int IdFinca { get; set; }
        public string TipoCultivo { get; set; }
        public int EdadMeses { get; set; }
        public DateTime FechaSiembra { get; set; }
        public string EstadoSalud { get; set; }
    }
}
