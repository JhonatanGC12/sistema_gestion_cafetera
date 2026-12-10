using Microsoft.Extensions.Logging;
using sistema_gestion_cafetera.Application.Calendario;
using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Application.Services
{
    public class CalendarioGeneradorService : ICalendarioGenerador
    {
        /// <summary>
        /// "true" = el calendario también incluye aplicaciones cuya fecha ya pasó (útil si el stakeholder
        /// quiere ver el plan completo desde la siembra). Por defecto solo se agenda de hoy en adelante,
        /// porque avisar de algo que ya pasó no le sirve al caficultor.
        /// </summary>
        public const string ClaveIncluirPasadas = "Calendario:IncluirAplicacionesPasadas";

        private readonly IReglaFertilizacionRepository _reglas;
        private readonly ICalendarioHistorialRepository _calendario;
        private readonly INotificacionService _notificaciones;
        private readonly TimeProvider _reloj;
        private readonly IConfiguration _configuracion;
        private readonly ILogger<CalendarioGeneradorService> _logger;

        public CalendarioGeneradorService(
            IReglaFertilizacionRepository reglas,
            ICalendarioHistorialRepository calendario,
            INotificacionService notificaciones,
            TimeProvider reloj,
            IConfiguration configuracion,
            ILogger<CalendarioGeneradorService> logger)
        {
            _reglas = reglas;
            _calendario = calendario;
            _notificaciones = notificaciones;
            _reloj = reloj;
            _configuracion = configuracion;
            _logger = logger;
        }

        public async Task<int> AsegurarAsync(CultivoLote cultivo)
        {
            if (cultivo == null)
                throw new ArgumentNullException(nameof(cultivo));

            // Contrato: el calendario es "para un cultivo sano" (D-02).
            if (!EstadosSalud.EsSano(cultivo.EstadoSalud))
                return 0;

            // Idempotente: GET /calendario y el registro del cultivo pueden llamar a esto varias veces.
            if (await _calendario.ExisteCalendarioAsync(cultivo.IdCultivo))
                return 0;

            var reglas = await _reglas.GetByTipoCultivoAsync(cultivo.TipoCultivo);
            if (reglas.Count == 0)
            {
                _logger.LogInformation(
                    "Cultivo {IdCultivo}: no hay reglas de fertilizacion para el tipo '{Tipo}'; calendario vacio.",
                    cultivo.IdCultivo, cultivo.TipoCultivo);
                return 0;
            }

            DateTime? desde = IncluirPasadas() ? null : _reloj.GetLocalNow().Date;

            var aplicaciones = GeneradorCalendario.Generar(cultivo.FechaSiembra, cultivo.EdadCultivo, reglas, desde);
            if (aplicaciones.Count == 0)
                return 0;

            var eventos = aplicaciones
                .Select(a => new EventoCalendario
                {
                    IdCultivo = cultivo.IdCultivo,
                    IdInsumo = a.IdInsumo,
                    FechaRecomendada = a.Fecha,
                    CantidadAplicar = a.Cantidad
                })
                .ToList();

            await _calendario.AddEventosAsync(eventos);

            // RN-03: dos alertas por evento (una semana antes y el día de la aplicación).
            foreach (var evento in eventos)
                await _notificaciones.ProgramarAsync(evento);

            _logger.LogInformation(
                "Cultivo {IdCultivo}: calendario generado con {Eventos} evento(s) y {Notificaciones} notificacion(es).",
                cultivo.IdCultivo, eventos.Count, eventos.Count * 2);

            return eventos.Count;
        }

        public Task InvalidarAsync(int idCultivo) =>
            _calendario.DeleteCalendarioByCultivoAsync(idCultivo);

        private bool IncluirPasadas() =>
            bool.TryParse(_configuracion[ClaveIncluirPasadas], out var valor) && valor;
    }
}
