using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Infrastructure.Data;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// Levanta la API real en memoria con una base SQLite temporal (nunca toca sistema_cafetero.db).
    /// El esquema se crea con las migraciones reales del proyecto (Database.Migrate()),
    /// así las FK y columnas son las mismas que en producción.
    /// </summary>
    public class HistorialApiFactory : WebApplicationFactory<Program>
    {
        private const string VariableConexion = "ConnectionStrings__DefaultConnection";

        // Las pruebas viven en el mismo proyecto web (carpeta Tests/), así que WebApplicationFactory
        // no puede deducir la raíz del proyecto; se la indicamos con esta variable.
        private const string VariableRaiz = "ASPNETCORE_TEST_CONTENTROOT_SISTEMA_GESTION_CAFETERA";

        private readonly string _rutaDb =
            Path.Combine(Path.GetTempPath(), $"cafetera_tests_{Guid.NewGuid():N}.db");

        private readonly string _conexionAnterior;
        private readonly string _raizAnterior;
        private readonly string _raizProyecto = BuscarRaizDelProyecto();

        public HistorialApiFactory()
        {
            // Program.cs lee ConnectionStrings:DefaultConnection al crear el builder;
            // una variable de entorno tiene prioridad sobre appsettings.json.
            _conexionAnterior = Environment.GetEnvironmentVariable(VariableConexion);
            _raizAnterior = Environment.GetEnvironmentVariable(VariableRaiz);

            Environment.SetEnvironmentVariable(VariableConexion, $"Data Source={_rutaDb}");
            Environment.SetEnvironmentVariable(VariableRaiz, _raizProyecto);
        }

        /// <summary>Sube desde bin/Debug/net10.0 hasta la carpeta que contiene el .csproj.</summary>
        internal static string BuscarRaizDelProyecto()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "sistema_gestion_cafetera.csproj")))
                dir = dir.Parent;

            return dir?.FullName ?? AppContext.BaseDirectory;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseContentRoot(_raizProyecto);
        }

        protected override IHost CreateHost(IHostBuilder builder)
        {
            var host = base.CreateHost(builder);

            using var scope = host.Services.CreateScope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();

            return host;
        }

        /// <summary>
        /// Crea Usuario -> Finca -> Cultivo directamente en la BD de pruebas (arrange) y devuelve el IdCultivo.
        /// Se hace por DbContext porque en develop aún no existen los endpoints de usuarios/fincas/cultivos.
        /// </summary>
        public int CrearCultivo()
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var cultivo = new CultivoLote
            {
                Finca = new Finca { Usuario = new Usuario { TelefonoContacto = "3001234567" } },
                TipoCultivo = "Castillo",
                EdadCultivo = 12,
                FechaSiembra = new DateTime(2025, 11, 10),
                EstadoSalud = "Sano"
            };

            db.Cultivos.Add(cultivo);
            db.SaveChanges();

            return cultivo.IdCultivo;
        }

        /// <summary>
        /// Crea Usuario -> Finca -> Cultivo -> Evento -> Notificacion en la BD de pruebas y devuelve el IdNotificacion.
        /// </summary>
        public int CrearNotificacion(string estado = "Enviado", string idMensajeProveedor = null)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var notificacion = new Notificacion
            {
                Evento = new EventoCalendario
                {
                    Cultivo = new CultivoLote
                    {
                        Finca = new Finca { Usuario = new Usuario { TelefonoContacto = "3001234567" } },
                        TipoCultivo = "Castillo",
                        EdadCultivo = 12,
                        FechaSiembra = new DateTime(2025, 11, 10),
                        EstadoSalud = "Sano"
                    },
                    FechaRecomendada = new DateTime(2026, 11, 15),
                    CantidadAplicar = 2.5f
                },
                FechaProgramada = new DateTime(2026, 11, 8),
                EstadoEnvio = estado,
                IdMensajeProveedor = idMensajeProveedor
            };

            db.Notificaciones.Add(notificacion);
            db.SaveChanges();

            return notificacion.IdNotificacion;
        }

        /// <summary>Inserta un insumo y una regla de fertilización directamente en la BD de pruebas.</summary>
        public void CrearRegla(
            string tipoCultivo, string nombreInsumo, string unidadMedida, int diasDesdeSiembra,
            int intervaloDias = 0, int repeticiones = 1, float cantidad = 2.5f)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            db.ReglasFertilizacion.Add(new ReglaFertilizacion
            {
                TipoCultivo = tipoCultivo,
                Insumo = new Insumo { NombreDescripcion = nombreInsumo, UnidadMedida = unidadMedida },
                DiasDesdeSiembra = diasDesdeSiembra,
                IntervaloDias = intervaloDias,
                Repeticiones = repeticiones,
                CantidadAplicar = cantidad
            });
            db.SaveChanges();
        }

        public List<Notificacion> LeerNotificacionesDelCultivo(int idCultivo)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            return db.Notificaciones.AsNoTracking()
                .Where(n => n.Evento.IdCultivo == idCultivo)
                .OrderBy(n => n.FechaProgramada)
                .ToList();
        }

        public Notificacion LeerNotificacion(int idNotificacion)
        {
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            return db.Notificaciones.AsNoTracking().First(n => n.IdNotificacion == idNotificacion);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            Environment.SetEnvironmentVariable(VariableConexion, _conexionAnterior);
            Environment.SetEnvironmentVariable(VariableRaiz, _raizAnterior);

            if (disposing)
            {
                SqliteConnection.ClearAllPools();
                foreach (var archivo in new[] { _rutaDb, _rutaDb + "-shm", _rutaDb + "-wal" })
                {
                    try { File.Delete(archivo); } catch (IOException) { /* basura temporal, no importa */ }
                }
            }
        }
    }
}
