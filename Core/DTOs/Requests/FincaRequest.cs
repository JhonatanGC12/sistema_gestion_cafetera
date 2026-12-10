using System.ComponentModel.DataAnnotations;

namespace sistema_gestion_cafetera.Core.DTOs.Requests
{
    /// <summary>
    /// POST /api/v1/fincas y PUT /api/v1/fincas/{id}.
    /// Contrato: { "nombre": "string", "ubicacion": "string" } (TC-FIN-002, TC-FIN-006).
    /// "idUsuario" es OPCIONAL y no está en el contrato: mientras no haya autenticación sirve
    /// para indicar el dueño; si se omite, la finca queda a nombre del primer usuario registrado.
    /// </summary>
    public class FincaRequest
    {
        [Required(ErrorMessage = "El nombre de la finca es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "La ubicación de la finca es obligatoria.")]
        [StringLength(200, ErrorMessage = "La ubicación no puede superar los 200 caracteres.")]
        public string Ubicacion { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "El idUsuario debe ser un número positivo.")]
        public int? IdUsuario { get; set; }
    }
}
