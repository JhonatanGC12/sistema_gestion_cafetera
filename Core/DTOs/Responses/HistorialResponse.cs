namespace sistema_gestion_cafetera.Core.DTOs.Responses
{
    /// <summary>
    /// GET /api/v1/cultivos/{id}/historial
    /// Contrato: { "historial": [ "Día X: Se aplicó Y" ] }
    /// Solo una lista de textos: sin gráficas, estadísticas ni PDF (RN-04, D-05).
    /// </summary>
    public class HistorialResponse
    {
        public List<string> Historial { get; set; } = new List<string>();
    }
}
