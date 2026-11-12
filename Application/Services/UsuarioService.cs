using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Application.Services
{
    public class UsuarioService : IUsuarioService
    {
        private readonly IUsuarioRepository _usuarioRepository;

        public UsuarioService(IUsuarioRepository usuarioRepository)
        {
            _usuarioRepository = usuarioRepository;
        }

        public async Task<IEnumerable<UsuarioResponse>> ListarAsync()
        {
            var usuarios = await _usuarioRepository.GetAllAsync();
            return usuarios.Select(Mapear).ToList();
        }

        public async Task<Resultado<UsuarioResponse>> ObtenerAsync(int idUsuario)
        {
            var usuario = await _usuarioRepository.GetByIdAsync(idUsuario);
            if (usuario == null)
                return Resultado<UsuarioResponse>.Fallo(TipoError.NoEncontrado, $"El usuario {idUsuario} no existe.");

            return Resultado<UsuarioResponse>.Ok(Mapear(usuario));
        }

        public async Task<Resultado<UsuarioResponse>> CrearAsync(UsuarioRequest request)
        {
            var usuario = new Usuario { TelefonoContacto = request.TelefonoContacto.Trim() };

            var creado = await _usuarioRepository.AddAsync(usuario);
            return Resultado<UsuarioResponse>.Ok(Mapear(creado));
        }

        public async Task<Resultado<UsuarioResponse>> ActualizarAsync(int idUsuario, UsuarioRequest request)
        {
            var usuario = await _usuarioRepository.GetByIdAsync(idUsuario);
            if (usuario == null)
                return Resultado<UsuarioResponse>.Fallo(TipoError.NoEncontrado, $"El usuario {idUsuario} no existe.");

            usuario.TelefonoContacto = request.TelefonoContacto.Trim();
            await _usuarioRepository.UpdateAsync(usuario);

            return Resultado<UsuarioResponse>.Ok(Mapear(usuario));
        }

        private static UsuarioResponse Mapear(Usuario u) => new UsuarioResponse
        {
            IdUsuario = u.IdUsuario,
            TelefonoContacto = u.TelefonoContacto
        };
    }
}
