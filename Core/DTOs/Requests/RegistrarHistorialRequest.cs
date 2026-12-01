using System.ComponentModel.DataAnnotations;

namespace sistema_gestion_cafetera.Core.DTOs.Requests
{
    /// <summary>
    /// POST /api/v1/cultivos/{id}/historial
    /// RN-04: el historial es una lista simple en texto con el formato "Día X: Se aplicó Y".
    /// Ejemplo del contrato / CP-09: { "registro": "Día 15: Se aplicó Urea" }
    /// </summary>
    public class RegistrarHistorialRequest
    {
        // Día <número>: Se aplicó <algo>   (una sola línea; X numérico; Y no vacío)
        public const string FormatoRegex = @"^\s*Día [0-9]+: Se aplicó \S.*$";

        public const string MensajeFormatoInvalido =
            "Formato de registro inválido. Use el formato \"Día X: Se aplicó Y\" (ej. \"Día 15: Se aplicó Urea\").";

        [Required(ErrorMessage = MensajeFormatoInvalido)]
        [RegularExpression(FormatoRegex, ErrorMessage = MensajeFormatoInvalido)]
        public string Registro { get; set; }
    }
}
