namespace sistema_gestion_cafetera.Core.DTOs.Responses
{
    /// <summary>
    /// GET /api/v1/cultivos/{id}/calendario
    /// Contrato: { "calendario": [ { "fechaAplicacion", "insumo", "cantidad" } ] }
    /// </summary>
    public class CalendarioResponse
    {
        public List<CalendarioItemResponse> Calendario { get; set; } = new List<CalendarioItemResponse>();
    }
}
