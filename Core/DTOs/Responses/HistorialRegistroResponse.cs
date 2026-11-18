namespace sistema_gestion_cafetera.Core.DTOs.Responses
{
    /// <summary>
    /// Respuesta de POST /api/v1/cultivos/{id}/historial (201 Created).
    /// El contrato solo define el código y el texto "Registro añadido con éxito".
    /// </summary>
    public class HistorialRegistroResponse
    {
        public string Mensaje { get; set; }
        public string Registro { get; set; }
    }
}
