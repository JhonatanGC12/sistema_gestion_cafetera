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

        public async Task<IEnumerable<FincaResponse>> ListarAsync(int? idUsuario)
        {
            var fincas = idUsuario.HasValue
                ? await _fincaRepository.GetAllByUsuarioAsync(idUsuario.Value)
                : await _fincaRepository.GetAllAsync();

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
            var dueno = await ResolverDuenoAsync(request.IdUsuario);
            if (!dueno.Exito)
                return Resultado<FincaResponse>.Fallo(dueno.Error, dueno.Mensaje);

            var creada = await _fincaRepository.AddAsync(new Finca
            {
                IdUsuario = dueno.Valor,
                Nombre = request.Nombre.Trim(),
                Ubicacion = request.Ubicacion.Trim()
            });
            return Resultado<FincaResponse>.Ok(Mapear(creada));
        }

        public async Task<Resultado<FincaResponse>> ActualizarAsync(int idFinca, FincaRequest request)
        {
            var finca = await _fincaRepository.GetByIdAsync(idFinca);
            if (finca == null)
                return Resultado<FincaResponse>.Fallo(TipoError.NoEncontrado, $"La finca {idFinca} no existe.");

            // idUsuario es opcional en el PUT: si no viene, la finca conserva a su dueño.
            if (request.IdUsuario.HasValue)
            {
                if (!await _usuarioRepository.ExistsAsync(request.IdUsuario.Value))
                    return Resultado<FincaResponse>.Fallo(TipoError.Validacion, $"El usuario {request.IdUsuario.Value} no existe.");

                finca.IdUsuario = request.IdUsuario.Value;
            }

            finca.Nombre = request.Nombre.Trim();
            finca.Ubicacion = request.Ubicacion.Trim();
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

        /// <summary>
        /// Dueño de la finca. El contrato no manda idUsuario (aún no hay autenticación), así que:
        /// con idUsuario se valida que exista; sin idUsuario se usa el primer usuario registrado.
        /// </summary>
        private async Task<Resultado<int>> ResolverDuenoAsync(int? idUsuario)
        {
            if (idUsuario.HasValue)
            {
                return await _usuarioRepository.ExistsAsync(idUsuario.Value)
                    ? Resultado<int>.Ok(idUsuario.Value)
                    : Resultado<int>.Fallo(TipoError.Validacion, $"El usuario {idUsuario.Value} no existe.");
            }

            var primero = (await _usuarioRepository.GetAllAsync())
                .OrderBy(u => u.IdUsuario)
                .FirstOrDefault();

            return primero != null
                ? Resultado<int>.Ok(primero.IdUsuario)
                : Resultado<int>.Fallo(TipoError.Validacion,
                    "No hay usuarios registrados. Cree uno en POST /api/v1/usuarios o envíe idUsuario.");
        }

        private static FincaResponse Mapear(Finca f) => new FincaResponse
        {
            IdFinca = f.IdFinca,
            IdUsuario = f.IdUsuario,
            Nombre = f.Nombre,
            Ubicacion = f.Ubicacion
        };
    }
}
