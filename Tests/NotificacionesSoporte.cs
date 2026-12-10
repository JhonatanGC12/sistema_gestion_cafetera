using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Core.Interfaces;
using sistema_gestion_cafetera.Infrastructure.Data;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// Base SQLite en memoria con el esquema real (migraciones del proyecto).
    /// Cada instancia es una base nueva y vacía, así las pruebas no se afectan entre sí.
    /// </summary>
    public sealed class BaseDeDatosDePrueba : IDisposable
    {
        private readonly SqliteConnection _conexion;

        public BaseDeDatosDePrueba()
        {
            _conexion = new SqliteConnection("DataSource=:memory:");
            _conexion.Open();

            using var db = CrearContexto();
            db.Database.Migrate();
        }

        public AppDbContext CrearContexto()
        {
            var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conexion).Options;
            return new AppDbContext(opciones);
        }

        /// <summary>
        /// Crea Usuario -> Finca -> Cultivo -> (Insumo) -> EventoCalendario y devuelve el IdEvento.
        /// Pasar insumo = null crea un evento sin insumo (IdInsumo es opcional en el modelo).
        /// </summary>
        public int CrearEvento(
            DateTime fechaRecomendada,
            string telefono = "3001234567",
            string insumo = "Urea",
            float cantidad = 2.5f,
            string unidadMedida = null)
        {
            using var db = CrearContexto();

            var evento = new EventoCalendario
            {
                Cultivo = new CultivoLote
                {
                    Finca = new Finca { Usuario = new Usuario { TelefonoContacto = telefono } },
                    TipoCultivo = "Castillo",
                    EdadCultivo = 12,
                    FechaSiembra = new DateTime(2025, 11, 10),
                    EstadoSalud = "Sano"
                },
                Insumo = insumo == null ? null : new Insumo { NombreDescripcion = insumo, UnidadMedida = unidadMedida },
                FechaRecomendada = fechaRecomendada,
                CantidadAplicar = cantidad
            };

            db.EventosCalendario.Add(evento);
            db.SaveChanges();

            return evento.IdEvento;
        }

        public void Dispose() => _conexion.Dispose();
    }

    public record MensajeEnviado(string Numero, string Mensaje);

    /// <summary>Reemplazo de IWhatsAppService: nunca llama a Meta, solo registra lo que se enviaría.</summary>
    public class WhatsAppFalso : IWhatsAppService
    {
        public List<MensajeEnviado> Enviados { get; } = new List<MensajeEnviado>();

        /// <summary>Si es true, simula que Meta rechaza el mensaje (el servicio real lanza excepción).</summary>
        public bool Fallar { get; set; }

        public async Task<bool> EnviarMensajeTextoAsync(string numeroDestino, string mensaje)
        {
            await EnviarMensajeTextoConIdAsync(numeroDestino, mensaje);
            return true;
        }

        public Task<string> EnviarMensajeTextoConIdAsync(string numeroDestino, string mensaje)
        {
            if (Fallar)
                throw new Exception("Meta no disponible (simulado)");

            Enviados.Add(new MensajeEnviado(numeroDestino, mensaje));
            return Task.FromResult($"wamid.FALSO{Enviados.Count}");
        }

        public Task<bool> EnviarPlantillaAsync(string numeroDestino, string nombrePlantilla, string idioma = "es")
            => throw new NotImplementedException("El servicio de notificaciones usa texto plano.");

        public bool VerificarTokenWebhook(string mode, string token) => false;
    }
}
