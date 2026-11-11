using System.ComponentModel.DataAnnotations;

namespace sistema_gestion_cafetera.Core.DTOs.Requests
{
    public class RegistrarCultivoRequest
    {
        [Required(ErrorMessage = "Faltan datos (el sistema no permite continuar si no proporciona el tipo de cultivo).")]
        public string TipoCultivo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Faltan datos (el sistema no permite continuar si no proporciona la edad).")]
        [Range(0, 600, ErrorMessage = "La edad del cultivo debe ser un número válido.")]
        public int? EdadMeses { get; set; }

        [Required(ErrorMessage = "Faltan datos (el sistema no permite continuar si no proporciona la fecha de siembra).")]
        public DateTime? FechaSiembra { get; set; }
    }
}