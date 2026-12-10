using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>App real con el reloj fijo: "hoy" es siempre el 10-mar-2026, así las fechas del flujo no dependen del día de ejecución.</summary>
    public class RelojFijoApiFactory : HistorialApiFactory
    {
        public static readonly DateTime Hoy = new DateTime(2026, 3, 10);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(servicios => servicios.AddSingleton<TimeProvider>(new RelojFijo(Hoy)));
        }
    }

    /// <summary>
    /// SDGCC-77 · Recorre el flujo real del caficultor a través de TODOS los grupos de endpoints del contrato:
    /// usuario -> finca -> cultivo -> calendario (generado) -> notificaciones programadas -> historial -> webhook.
    /// Usa la aplicación completa (DI, migraciones, SQLite real).
    /// </summary>
    [Collection("ApiFactory")]
    public class FlujoCompletoTests : IClassFixture<RelojFijoApiFactory>
    {
        private readonly RelojFijoApiFactory _factory;
        private readonly HttpClient _client;

        public FlujoCompletoTests(RelojFijoApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        private static string Fecha(DateTime fecha) => fecha.ToString("yyyy-MM-dd");

        [Fact] // CP-07 + RN-03 de punta a punta
        public async Task RegistrarCultivo_GeneraElCalendarioConUnidad_YProgramaDosAlertasPorEvento()
        {
            // Regla sintética: 1 aplicación a los 40 días de la siembra, 2.5 kg.
            _factory.CrearRegla("TipoFlujoA", "Fertilizante flujo A", "kg", diasDesdeSiembra: 40, cantidad: 2.5f);

            var siembra = RelojFijoApiFactory.Hoy.AddDays(-10);                 // hace 10 días
            var fechaEsperada = siembra.AddDays(40);                   // dentro de 30 días

            var usuario = await ApiAyuda.CrearUsuario(_client);
            var finca = await ApiAyuda.CrearFinca(_client, idUsuario: usuario.IdUsuario);
            var cultivo = await ApiAyuda.CrearCultivo(_client, finca.IdFinca, "TipoFlujoA", 3, Fecha(siembra));

            // GET /calendario: un evento, con la unidad en la cantidad (contrato: string)
            var respuesta = await _client.GetAsync($"/api/v1/cultivos/{cultivo.IdCultivo}/calendario");
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var calendario = await respuesta.Content.ReadFromJsonAsync<CalendarioResponse>();
            var item = Assert.Single(calendario.Calendario);
            Assert.Equal(Fecha(fechaEsperada), item.FechaAplicacion);
            Assert.Equal("Fertilizante flujo A", item.Insumo);
            Assert.Equal("2.5 kg", item.Cantidad);

            // RN-03: dos notificaciones, una semana antes y el día de la aplicación, ambas pendientes
            var notificaciones = _factory.LeerNotificacionesDelCultivo(cultivo.IdCultivo);
            Assert.Equal(2, notificaciones.Count);
            Assert.Equal(fechaEsperada.AddDays(-7).Date, notificaciones[0].FechaProgramada.Date);
            Assert.Equal(fechaEsperada.Date, notificaciones[1].FechaProgramada.Date);
            Assert.All(notificaciones, n => Assert.Equal("Pendiente", n.EstadoEnvio));
        }

        [Fact] // GET /calendario repetido no duplica eventos ni notificaciones (idempotente)
        public async Task ConsultarElCalendarioVariasVeces_NoDuplicaNada()
        {
            _factory.CrearRegla("TipoFlujoB", "Fertilizante flujo B", "kg", diasDesdeSiembra: 20);
            var usuario = await ApiAyuda.CrearUsuario(_client);
            var finca = await ApiAyuda.CrearFinca(_client, idUsuario: usuario.IdUsuario);
            var cultivo = await ApiAyuda.CrearCultivo(_client, finca.IdFinca, "TipoFlujoB", 1, Fecha(RelojFijoApiFactory.Hoy.AddDays(-5)));

            for (var i = 0; i < 3; i++)
                Assert.Equal(HttpStatusCode.OK, (await _client.GetAsync($"/api/v1/cultivos/{cultivo.IdCultivo}/calendario")).StatusCode);

            var calendario = await _client.GetFromJsonAsync<CalendarioResponse>($"/api/v1/cultivos/{cultivo.IdCultivo}/calendario");
            Assert.Single(calendario.Calendario);
            Assert.Equal(2, _factory.LeerNotificacionesDelCultivo(cultivo.IdCultivo).Count);
        }

        [Fact] // cambiar la fecha de siembra (PUT) recalcula el calendario y las alertas
        public async Task ActualizarLaFechaDeSiembra_RecalculaElCalendario()
        {
            _factory.CrearRegla("TipoFlujoC", "Fertilizante flujo C", "kg", diasDesdeSiembra: 40);
            var usuario = await ApiAyuda.CrearUsuario(_client);
            var finca = await ApiAyuda.CrearFinca(_client, idUsuario: usuario.IdUsuario);
            var siembra1 = RelojFijoApiFactory.Hoy.AddDays(-10);
            var cultivo = await ApiAyuda.CrearCultivo(_client, finca.IdFinca, "TipoFlujoC", 3, Fecha(siembra1));

            var siembra2 = RelojFijoApiFactory.Hoy.AddDays(-5);
            var put = await _client.PutAsJsonAsync($"/api/v1/cultivos/{cultivo.IdCultivo}",
                new { tipoCultivo = "TipoFlujoC", edadMeses = 3, fechaSiembra = Fecha(siembra2) });
            Assert.Equal(HttpStatusCode.OK, put.StatusCode);

            var calendario = await _client.GetFromJsonAsync<CalendarioResponse>($"/api/v1/cultivos/{cultivo.IdCultivo}/calendario");
            Assert.Equal(Fecha(siembra2.AddDays(40)), Assert.Single(calendario.Calendario).FechaAplicacion);
            Assert.Equal(2, _factory.LeerNotificacionesDelCultivo(cultivo.IdCultivo).Count); // no quedan alertas viejas
        }

        [Fact] // tipo de cultivo sin reglas: el calendario es válido pero vacío
        public async Task CultivoSinReglas_DevuelveCalendarioVacio()
        {
            var usuario = await ApiAyuda.CrearUsuario(_client);
            var finca = await ApiAyuda.CrearFinca(_client, idUsuario: usuario.IdUsuario);
            var cultivo = await ApiAyuda.CrearCultivo(_client, finca.IdFinca, "TipoSinReglas", 3, "2025-01-15");

            var calendario = await _client.GetFromJsonAsync<CalendarioResponse>($"/api/v1/cultivos/{cultivo.IdCultivo}/calendario");

            Assert.Empty(calendario.Calendario);
        }

        [Fact] // borrar el cultivo borra su calendario y sus alertas (cascada)
        public async Task BorrarElCultivo_BorraSuCalendarioYSusNotificaciones()
        {
            _factory.CrearRegla("TipoFlujoD", "Fertilizante flujo D", "kg", diasDesdeSiembra: 40);
            var usuario = await ApiAyuda.CrearUsuario(_client);
            var finca = await ApiAyuda.CrearFinca(_client, idUsuario: usuario.IdUsuario);
            var cultivo = await ApiAyuda.CrearCultivo(_client, finca.IdFinca, "TipoFlujoD", 3, Fecha(RelojFijoApiFactory.Hoy.AddDays(-10)));
            Assert.Equal(2, _factory.LeerNotificacionesDelCultivo(cultivo.IdCultivo).Count);

            Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/v1/cultivos/{cultivo.IdCultivo}")).StatusCode);

            Assert.Empty(_factory.LeerNotificacionesDelCultivo(cultivo.IdCultivo));
            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/cultivos/{cultivo.IdCultivo}/calendario")).StatusCode);
        }

        [Fact] // TC-HIS-001/002 dentro del mismo flujo: cultivo creado por la API, no por la base
        public async Task Historial_FuncionaConUnCultivoCreadoPorLaApi()
        {
            var cultivo = await ApiAyuda.CrearCultivoCompleto(_client);
            var url = $"/api/v1/cultivos/{cultivo.IdCultivo}/historial";

            var crear = await _client.PostAsJsonAsync(url, new { registro = "Día 15: Se aplicó Urea" });
            Assert.Equal(HttpStatusCode.Created, crear.StatusCode);

            var historial = await _client.GetFromJsonAsync<HistorialResponse>(url);
            Assert.Equal(new[] { "Día 15: Se aplicó Urea" }, historial.Historial.ToArray());
        }

        [Fact] // CP-08 con cultivo creado por la API
        public async Task Calendario_CultivoInexistente_404()
        {
            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/api/v1/cultivos/987654/calendario")).StatusCode);
        }

        [Fact] // CP-10 + webhook: despachar con la app real y luego confirmar entrega
        public async Task Despachar_YLuegoElWebhookConfirmaLaEntrega()
        {
            var id = _factory.CrearNotificacion(estado: "Enviado", idMensajeProveedor: "wamid.FLUJO1");

            var despacho = await _client.PostAsync("/api/v1/notificaciones/despachar", null);
            Assert.Equal(HttpStatusCode.Accepted, despacho.StatusCode);

            var cuerpo = @"{""entry"":[{""changes"":[{""value"":{""statuses"":[{""id"":""wamid.FLUJO1"",""status"":""delivered""}]}}]}]}";
            var webhook = await _client.PostAsync("/api/v1/notificaciones/webhook-estado",
                new StringContent(cuerpo, Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.OK, webhook.StatusCode);
            Assert.Equal("Entregado", _factory.LeerNotificacion(id).EstadoEnvio);
        }

        [Fact] // SDGCC-71: la interfaz web (otro origen) puede llamar a la API
        public async Task Cors_PermiteElOrigenDeLaInterfaz()
        {
            var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/v1/fincas");
            peticion.Headers.Add("Origin", "http://localhost:5173");

            var respuesta = await _client.SendAsync(peticion);

            Assert.True(respuesta.Headers.TryGetValues("Access-Control-Allow-Origin", out var valores));
            Assert.Equal("http://localhost:5173", valores.Single());
        }

        [Fact]
        public async Task Cors_NoPermiteUnOrigenDesconocido()
        {
            var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/v1/fincas");
            peticion.Headers.Add("Origin", "http://sitio-malicioso.example");

            var respuesta = await _client.SendAsync(peticion);

            Assert.False(respuesta.Headers.Contains("Access-Control-Allow-Origin"));
        }
    }
}
