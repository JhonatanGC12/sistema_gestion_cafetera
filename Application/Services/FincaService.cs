using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Application.Services
{
    public class FincaService : IFincaService
    {
        private readonly IFincaRepository _fincaRepository;
        private readonly IUsuarioRepository _usuarioRepository;

        public FincaService(IFincaRepository fincaRepository, IUsuarioRepository usuarioRepository)
        {
            _fincaRepository = fincaRepository;
            _usuarioRepository = usuarioRepository;
        }

        public async Task<IEnumerable<FincaResponse>> ListarPorUsuarioAsync(int idUsuario)
        {
            var fincas = await _fincaRepository.GetAllByUsuarioAsync(idUsuario);
            return fincas.Select(Mapear).ToList();
        }

        public async Task<Resultado<FincaResponse>> ObtenerAsync(int idFinca)
        {
            var finca = await _fincaRepository.GetByIdAsync(idFinca);
            if (finca == null)
                return Resultado<FincaResponse>.Fallo(TipoError.NoEncontrado, $"La finca {idFinca} no existe.");

            return Resultado<FincaResponse>.Ok(Mapear(finca));
        }

        public async Task<Resultado<FincaResponse>> CrearAsync(FincaRequest request)
        {
            // FK Fincas.IdUsuario -> Usuarios.IdUsuario: el dueño debe existir.
            var idUsuario = request.IdUsuario.Value;
            if (!await _usuarioRepository.ExistsAsync(idUsuario))
                return Resultado<FincaResponse>.Fallo(TipoError.Validacion, $"El usuario {idUsuario} no existe.");

            var creada = await _fincaRepository.AddAsync(new Finca { IdUsuario = idUsuario });
            return Resultado<FincaResponse>.Ok(Mapear(creada));
        }

        public async Task<Resultado<FincaResponse>> ActualizarAsync(int idFinca, FincaRequest request)
        {
            var finca = await _fincaRepository.GetByIdAsync(idFinca);
            if (finca == null)
                return Resultado<FincaResponse>.Fallo(TipoError.NoEncontrado, $"La finca {idFinca} no existe.");

            var idUsuario = request.IdUsuario.Value;
            if (!await _usuarioRepository.ExistsAsync(idUsuario))
                return Resultado<FincaResponse>.Fallo(TipoError.Validacion, $"El usuario {idUsuario} no existe.");

            finca.IdUsuario = idUsuario;
            await _fincaRepository.UpdateAsync(finca);

            return Resultado<FincaResponse>.Ok(Mapear(finca));
        }

        public async Task<Resultado> EliminarAsync(int idFinca)
        {
            var finca = await _fincaRepository.GetByIdAsync(idFinca);
            if (finca == null)
                return Resultado.Fallo(TipoError.NoEncontrado, $"La finca {idFinca} no existe.");

            // La FK es ON DELETE CASCADE: también se borran los cultivos de la finca
            // (y sus eventos de calendario e historial).
            await _fincaRepository.DeleteAsync(idFinca);
            return Resultado.Ok();
        }

        private static FincaResponse Mapear(Finca f) => new FincaResponse
        {
            IdFinca = f.IdFinca,
            IdUsuario = f.IdUsuario
        };
    }
}
