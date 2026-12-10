using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Infrastructure.External;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>App real con el token de verificación de Meta configurado (sin App Secret).</summary>
    public class WebhookApiFactory : HistorialApiFactory
    {
        public const string TokenDeVerificacion = "token-de-prueba";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(Ajustes()));
        }

        protected virtual Dictionary<string, string> Ajustes() => new Dictionary<string, string>
        {
            ["WhatsApp:WebhookVerifyToken"] = TokenDeVerificacion,
            ["WhatsApp:AppSecret"] = ""
        };
    }

    /// <summary>App real que además exige la firma X-Hub-Signature-256 (modo producción).</summary>
    public class WebhookFirmadoApiFactory : WebhookApiFactory
    {
        public const string AppSecret = "secreto-de-prueba";

        protected override Dictionary<string, string> Ajustes()
        {
            var ajustes = base.Ajustes();
            ajustes["WhatsApp:AppSecret"] = AppSecret;
            return ajustes;
        }
    }

    /// <summary>TC-NOT-002 y verificación del webhook, contra la API real.</summary>
    [Collection("ApiFactory")]
    public class WebhookEstadoEndpointsTests : IClassFixture<WebhookApiFactory>
    {
        private const string Url = "/api/v1/notificaciones/webhook-estado";
        private readonly WebhookApiFactory _factory;
        private readonly HttpClient _client;

        public WebhookEstadoEndpointsTests(WebhookApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        private static StringContent Json(string texto) => new StringContent(texto, Encoding.UTF8, "application/json");

        // ---------- GET: verificación de Meta ----------

        [Fact]
        public async Task Get_ConElTokenCorrecto_DevuelveElChallengeEnTextoPlano()
        {
            var respuesta = await _client.GetAsync(
                $"{Url}?hub.mode=subscribe&hub.verify_token={WebhookApiFactory.TokenDeVerificacion}&hub.challenge=1158201444");

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Equal("1158201444", await respuesta.Content.ReadAsStringAsync());
            Assert.StartsWith("text/plain", respuesta.Content.Headers.ContentType.MediaType);
        }

        [Theory]
        [InlineData("?hub.mode=subscribe&hub.verify_token=incorrecto&hub.challenge=1")]
        [InlineData("?hub.mode=subscribe&hub.challenge=1")]
        [InlineData("")]
        public async Task Get_ConTokenIncorrectoOFaltante_Devuelve403(string consulta)
        {
            var respuesta = await _client.GetAsync(Url + consulta);

            Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        }

        // ---------- POST ----------

        [Fact] // TC-NOT-002
        public async Task Post_FormatoDeLaMatriz_ActualizaElEstado_Y200()
        {
            var id = _factory.CrearNotificacion(estado: "Enviado");

            var respuesta = await _client.PostAsync(Url, Json($@"{{""idNotificacion"": ""{id}"", ""estado"": ""Entregado""}}"));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<WebhookEstadoResponse>();
            Assert.Equal("Estado de notificación actualizado", cuerpo.Mensaje);
            Assert.Equal(1, cuerpo.Actualizadas);
            Assert.Equal("Entregado", _factory.LeerNotificacion(id).EstadoEnvio);
        }

        [Fact]
        public async Task Post_FormatoDeLaMatriz_NotificacionInexistente_Devuelve404()
        {
            var respuesta = await _client.PostAsync(Url, Json(@"{""idNotificacion"": ""987654"", ""estado"": ""Entregado""}"));

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }

        [Theory]
        [InlineData(@"{""idNotificacion"": ""1"", ""estado"": ""Volando""}")]
        [InlineData(@"{""estado"": ""Entregado""}")]
        [InlineData("{ no es json")]
        public async Task Post_ConCuerpoInvalido_Devuelve400(string cuerpo)
        {
            var respuesta = await _client.PostAsync(Url, Json(cuerpo));

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact] // el contrato dice "Request Body: N/A"
        public async Task Post_SinCuerpo_Devuelve200()
        {
            var respuesta = await _client.PostAsync(Url, null);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        }

        [Fact]
        public async Task Post_PayloadDeMeta_ActualizaPorIdDeMensaje()
        {
            var id = _factory.CrearNotificacion(estado: "Enviado", idMensajeProveedor: "wamid.INTEGRACION1");
            var payload = @"{""entry"":[{""changes"":[{""value"":{""statuses"":[
                {""id"":""wamid.INTEGRACION1"",""status"":""read"",""timestamp"":""1700000000""}]}}]}]}";

            var respuesta = await _client.PostAsync(Url, Json(payload));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Equal("Leido", _factory.LeerNotificacion(id).EstadoEnvio);
        }

        [Fact] // Meta debe recibir 200 aunque el id no sea nuestro; si no, reintenta sin fin
        public async Task Post_PayloadDeMeta_ConIdDesconocido_Devuelve200()
        {
            var payload = @"{""entry"":[{""changes"":[{""value"":{""statuses"":[
                {""id"":""wamid.AJENO"",""status"":""delivered""}]}}]}]}";

            var respuesta = await _client.PostAsync(Url, Json(payload));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<WebhookEstadoResponse>();
            Assert.Equal(1, cuerpo.NoEncontradas);
        }
    }

    [Collection("ApiFactory")]
    public class WebhookEstadoFirmaTests : IClassFixture<WebhookFirmadoApiFactory>
    {
        private const string Url = "/api/v1/notificaciones/webhook-estado";
        private readonly WebhookFirmadoApiFactory _factory;
        private readonly HttpClient _client;

        public WebhookEstadoFirmaTests(WebhookFirmadoApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        private static HttpRequestMessage Peticion(string cuerpo, string firma)
        {
            var peticion = new HttpRequestMessage(HttpMethod.Post, Url)
            {
                Content = new StringContent(cuerpo, Encoding.UTF8, "application/json")
            };
            if (firma != null)
                peticion.Headers.Add(WebhookFirma.Cabecera, firma);
            return peticion;
        }

        [Fact]
        public async Task SinFirma_Devuelve401()
        {
            var respuesta = await _client.SendAsync(Peticion(@"{""idNotificacion"":""1"",""estado"":""Entregado""}", null));

            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }

        [Fact]
        public async Task ConFirmaIncorrecta_Devuelve401()
        {
            var respuesta = await _client.SendAsync(
                Peticion(@"{""idNotificacion"":""1"",""estado"":""Entregado""}", "sha256=deadbeef"));

            Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        }

        [Fact]
        public async Task ConFirmaCorrecta_ActualizaElEstado()
        {
            var id = _factory.CrearNotificacion(estado: "Enviado");
            var cuerpo = $@"{{""idNotificacion"":""{id}"",""estado"":""Entregado""}}";
            var firma = WebhookFirma.Calcular(WebhookFirmadoApiFactory.AppSecret, cuerpo);

            var respuesta = await _client.SendAsync(Peticion(cuerpo, firma));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Equal("Entregado", _factory.LeerNotificacion(id).EstadoEnvio);
        }
    }
}
