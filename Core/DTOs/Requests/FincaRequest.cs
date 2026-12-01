using System.ComponentModel.DataAnnotations;

namespace sistema_gestion_cafetera.Core.DTOs.Requests
{
    /// <summary>
    /// POST /api/v1/fincas y PUT /api/v1/fincas/{id}.
    /// OJO: el contrato pide "nombre" y "ubicacion", pero la tabla Fincas solo tiene
    /// IdFinca e IdUsuario, así que no hay dónde guardarlos. El único dato que la BD
    /// exige es el dueño (FK a Usuarios).
    /// </summary>
    public class FincaRequest
    {
        [Required(ErrorMessage = "El idUsuario es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "El idUsuario debe ser un número positivo.")]
        public int? IdUsuario { get; set; }
    }
}
