using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;
using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Core.Interfaces;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>App real con un servicio de notificaciones que siempre revienta (para probar el 500 uniforme).</summary>
    public class ErrorInternoApiFactory : HistorialApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(servicios => servicios.AddScoped<INotificacionService, NotificacionesQueFallan>());
        }

        private sealed class NotificacionesQueFallan : INotificacionService
        {
            public Task ProgramarAsync(sistema_gestion_cafetera.Core.Entities.EventoCalendario evento) =>
                throw new InvalidOperationException("detalle interno que NO debe llegar al cliente");

            public Task<DespachoNotificacionesResponse> DespacharAsync(DateTime fechaActual) =>
                throw new InvalidOperationException("detalle interno que NO debe llegar al cliente");

            public Task<WebhookEstadoResponse> ProcesarEstadosAsync(IEnumerable<EstadoMensajeProveedor> estados, DateTime ahora) =>
                throw new InvalidOperationException("detalle interno que NO debe llegar al cliente");
        }
    }

    /// <summary>SDGCC-72: forma única de los errores { mensaje, errores? }.</summary>
    [Collection("ApiFactory")]
    public class ErroresUniformesTests : IClassFixture<HistorialApiFactory>
    {
        private readonly HttpClient _client;

        public ErroresUniformesTests(HistorialApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        private static StringContent Json(string texto) => new StringContent(texto, Encoding.UTF8, "application/json");

        private static async Task<JsonElement> Cuerpo(HttpResponseMessage respuesta) =>
            JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;

        [Fact]
        public async Task Validacion_Devuelve400_ConMensajeYErroresPorCampo()
        {
            var respuesta = await _client.PostAsync("/api/v1/fincas", Json(@"{""nombre"": """"}"));

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            var cuerpo = await Cuerpo(respuesta);
            Assert.Equal("Datos inválidos o faltantes.", cuerpo.GetProperty("mensaje").GetString());
            var errores = cuerpo.GetProperty("errores");
            Assert.True(errores.TryGetProperty("nombre", out var deNombre) && deNombre.GetArrayLength() >= 1);
            Assert.True(errores.TryGetProperty("ubicacion", out _));
        }

        [Fact] // el cuerpo de un 400 NO es el ProblemDetails por defecto de ASP.NET
        public async Task Validacion_NoUsaElFormatoPorDefectoDeAspNet()
        {
            var respuesta = await _client.PostAsync("/api/v1/fincas", Json("{}"));

            var cuerpo = await Cuerpo(respuesta);
            Assert.False(cuerpo.TryGetProperty("title", out _));
            Assert.False(cuerpo.TryGetProperty("type", out _));
            Assert.False(cuerpo.TryGetProperty("traceId", out _));
        }

        [Fact]
        public async Task JsonRoto_Devuelve400_ConElMismoFormato()
        {
            var respuesta = await _client.PostAsync("/api/v1/fincas", Json("{ esto no es json"));

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            var cuerpo = await Cuerpo(respuesta);
            Assert.Equal("Datos inválidos o faltantes.", cuerpo.GetProperty("mensaje").GetString());
            Assert.True(cuerpo.TryGetProperty("errores", out _));
        }

        [Fact]
        public async Task TipoDeDatoIncorrecto_Devuelve400_ConElMismoFormato()
        {
            var respuesta = await _client.PostAsync(
                "/api/v1/fincas/1/cultivos",
                Json(@"{""tipoCultivo"": ""Castillo"", ""edadMeses"": ""muchos"", ""fechaSiembra"": ""2025-01-15""}"));

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            Assert.Equal("Datos inválidos o faltantes.", (await Cuerpo(respuesta)).GetProperty("mensaje").GetString());
        }

        [Fact]
        public async Task NoEncontrado_Devuelve404_SoloConMensaje()
        {
            var respuesta = await _client.GetAsync("/api/v1/cultivos/987654");

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
            var cuerpo = await Cuerpo(respuesta);
            Assert.Contains("no existe", cuerpo.GetProperty("mensaje").GetString());
            Assert.False(cuerpo.TryGetProperty("errores", out _));
        }

        [Fact]
        public async Task ErrorDeNegocio_Devuelve400_SoloConMensaje()
        {
            var respuesta = await _client.PostAsJsonAsync("/api/v1/fincas", new { nombre = "X", ubicacion = "Y", idUsuario = 987654 });

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            Assert.False(string.IsNullOrWhiteSpace((await Cuerpo(respuesta)).GetProperty("mensaje").GetString()));
        }

        // ---------- unidades ----------

        [Theory]
        [InlineData("TipoCultivo", "tipoCultivo")]
        [InlineData("$.edadMeses", "edadMeses")]
        [InlineData("$", "cuerpo")]
        [InlineData("", "cuerpo")]
        [InlineData(null, "cuerpo")]
        [InlineData("Registro", "registro")]
        public void NombreDeCampo_ConvierteACamelCase(string clave, string esperado)
        {
            Assert.Equal(esperado, RespuestasDeError.NombreDeCampo(clave));
        }

        [Fact]
        public void ErroresPorCampo_AgrupaYNoRepiteMensajes()
        {
            var estado = new ModelStateDictionary();
            estado.AddModelError("Nombre", "Obligatorio.");
            estado.AddModelError("Nombre", "Obligatorio.");
            estado.AddModelError("Nombre", "Muy largo.");
            estado.AddModelError("$.edadMeses", "");

            var errores = RespuestasDeError.ErroresPorCampo(estado);

            Assert.Equal(new[] { "Obligatorio.", "Muy largo." }, errores["nombre"]);
            Assert.Equal(new[] { "Valor no válido." }, errores["edadMeses"]);
        }
    }

    [Collection("ApiFactory")]
    public class ErrorInternoTests : IClassFixture<ErrorInternoApiFactory>
    {
        private readonly HttpClient _client;

        public ErrorInternoTests(ErrorInternoApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task ExcepcionNoControlada_Devuelve500_ConMensajeGenerico_SinDetallesInternos()
        {
            var respuesta = await _client.PostAsync("/api/v1/notificaciones/despachar", null);

            Assert.Equal(HttpStatusCode.InternalServerError, respuesta.StatusCode);
            var texto = await respuesta.Content.ReadAsStringAsync();
            var cuerpo = JsonDocument.Parse(texto).RootElement;
            Assert.Equal(RespuestasDeError.MensajeErrorInterno, cuerpo.GetProperty("mensaje").GetString());
            Assert.DoesNotContain("detalle interno", texto);
            Assert.DoesNotContain("InvalidOperationException", texto);
            Assert.DoesNotContain(" at sistema_gestion_cafetera", texto);
        }
    }
}
