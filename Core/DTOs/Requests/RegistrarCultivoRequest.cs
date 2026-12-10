using System.ComponentModel.DataAnnotations;

namespace sistema_gestion_cafetera.Core.DTOs.Requests
{
    /// <summary>
    /// POST /api/v1/fincas/{fincaId}/cultivos
    /// RN-01: solo son obligatorios tipo de cultivo, edad y fecha de siembra.
    /// Los tres campos son nullable a propósito: así un campo omitido llega como null
    /// y falla [Required] (con int/DateTime no nullable llegaría 0 / 0001-01-01 y pasaría).
    /// </summary>
    public class RegistrarCultivoRequest : IValidatableObject
    {
        [Required(ErrorMessage = "Faltan datos (el sistema no permite continuar si no proporciona el tipo de cultivo).")]
        [StringLength(100, ErrorMessage = "El tipo de cultivo no puede superar los 100 caracteres.")]
        public string TipoCultivo { get; set; }

        [Required(ErrorMessage = "Faltan datos (el sistema no permite continuar si no proporciona la edad).")]
        [Range(0, 600, ErrorMessage = "La edad del cultivo debe ser un número de meses entre 0 y 600.")]
        public int? EdadMeses { get; set; }

        [Required(ErrorMessage = "Faltan datos (el sistema no permite continuar si no proporciona la fecha de siembra).")]
        public DateTime? FechaSiembra { get; set; }

        // Esta validación solo corre si las anteriores ya pasaron.
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // El "hoy" sale del reloj inyectado (TimeProvider), no de DateTime.Today: así la regla se puede
            // probar con una fecha fija y no depende del día en que corra la prueba.
            var reloj = validationContext.GetService(typeof(TimeProvider)) as TimeProvider ?? TimeProvider.System;
            if (FechaSiembra.HasValue && FechaSiembra.Value.Date > reloj.GetLocalNow().Date)
            {
                yield return new ValidationResult(
                    "La fecha de siembra no puede ser futura.",
                    new[] { nameof(FechaSiembra) });
            }
        }
    }
}
