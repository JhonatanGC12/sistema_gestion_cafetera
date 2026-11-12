using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface IUsuarioService
    {
        Task<IEnumerable<UsuarioResponse>> ListarAsync();

        Task<Resultado<UsuarioResponse>> ObtenerAsync(int idUsuario);

        Task<Resultado<UsuarioResponse>> CrearAsync(UsuarioRequest request);

        Task<Resultado<UsuarioResponse>> ActualizarAsync(int idUsuario, UsuarioRequest request);
    }
}
