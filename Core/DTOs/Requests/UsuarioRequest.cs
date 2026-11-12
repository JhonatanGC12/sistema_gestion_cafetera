using System.ComponentModel.DataAnnotations;

namespace sistema_gestion_cafetera.Core.DTOs.Requests
{
    /// <summary>
    /// POST /api/v1/usuarios y PUT /api/v1/usuarios/{id}.
    /// La entidad Usuario solo guarda TelefonoContacto (se usa para SMS/WhatsApp).
    /// </summary>
    public class UsuarioRequest
    {
        [Required(ErrorMessage = "El teléfono de contacto es obligatorio.")]
        [RegularExpression(@"^\+?[0-9]{7,15}$",
            ErrorMessage = "El teléfono debe tener entre 7 y 15 dígitos, sin espacios, con '+' opcional al inicio.")]
        public string TelefonoContacto { get; set; }
    }
}
