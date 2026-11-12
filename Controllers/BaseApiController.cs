using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Core.Common;

namespace sistema_gestion_cafetera.Controllers
{
    /// <summary>
    /// Traduce el Resultado de un servicio a un código HTTP. Es lo único "lógico" que
    /// hacen los controllers.
    /// </summary>
    public abstract class BaseApiController : ControllerBase
    {
        protected IActionResult ErrorDe(Resultado resultado)
        {
            var cuerpo = new { mensaje = resultado.Mensaje };

            return resultado.Error switch
            {
                TipoError.NoEncontrado => NotFound(cuerpo),
                TipoError.Conflicto => Conflict(cuerpo),
                _ => BadRequest(cuerpo)
            };
        }
    }
}
