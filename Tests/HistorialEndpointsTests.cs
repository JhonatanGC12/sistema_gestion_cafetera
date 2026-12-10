using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// Pruebas de integración de GET/POST /api/v1/cultivos/{id}/historial
    /// contra el contrato, CP-09 y CA-04 (RF-04 / RN-04).
    /// Cada prueba crea su propio cultivo, así que no dependen entre sí.
    /// </summary>
    [Collection("ApiFactory")] // las fábricas usan variables de entorno: no deben crearse en paralelo
    public class HistorialEndpointsTests : IClassFixture<HistorialApiFactory>
    {
        private readonly HistorialApiFactory _factory;
        private readonly HttpClient _client;

        public HistorialEndpointsTests(HistorialApiFactory factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
        }

        private static string Url(int idCultivo) => $"/api/v1/cultivos/{idCultivo}/historial";

        private Task<HttpResponseMessage> Registrar(int idCultivo, string registro) =>
            _client.PostAsJsonAsync(Url(idCultivo), new { registro });

        private async Task<List<string>> ObtenerHistorial(int idCultivo)
        {
            var respuesta = await _client.GetAsync(Url(idCultivo));
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<HistorialResponse>();
            return cuerpo.Historial;
        }

        // ---------- POST ----------

        [Fact] // CP-09
        public async Task Post_FormatoValido_Devuelve201ConElRegistro()
        {
            var id = _factory.CrearCultivo();

            var respuesta = await Registrar(id, "Día 15: Se aplicó Urea");

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var cuerpo = await respuesta.Content.ReadFromJsonAsync<HistorialRegistroResponse>();
            Assert.Equal("Registro añadido con éxito", cuerpo.Mensaje);
            Assert.Equal("Día 15: Se aplicó Urea", cuerpo.Registro);
            Assert.EndsWith(Url(id), respuesta.Headers.Location.OriginalString);
        }

        [Fact] // CP-09 (evidencia: "consulta posterior GET /historial") y CA-04
        public async Task Post_LuegoGet_MuestraElRegistroEnTextoPlano()
        {
            var id = _factory.CrearCultivo();

            await Registrar(id, "Día 15: Se aplicó Urea");
            var historial = await ObtenerHistorial(id);

            Assert.Equal(new[] { "Día 15: Se aplicó Urea" }, historial);
        }

        [Fact]
        public async Task Post_GuardaElTextoSinEspaciosSobrantes()
        {
            var id = _factory.CrearCultivo();

            await Registrar(id, "  Día 3: Se aplicó Urea  ");

            Assert.Equal(new[] { "Día 3: Se aplicó Urea" }, await ObtenerHistorial(id));
        }

        [Theory]
        [InlineData("Se aplicó Urea")]
        [InlineData("Día X: Se aplicó Urea")]
        [InlineData("Día 15 Se aplicó Urea")]
        [InlineData("Día 15: Se aplicó")]
        [InlineData("Dia 15: Se aplicó Urea")]
        [InlineData("")]
        [InlineData("Día 15: Se aplicó Urea\nDía 16: Se aplicó Cal")]
        public async Task Post_FormatoInvalido_Devuelve400_YNoGuardaNada(string registro)
        {
            var id = _factory.CrearCultivo();

            var respuesta = await Registrar(id, registro);

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            Assert.Empty(await ObtenerHistorial(id)); // no se creó ningún registro
        }

        [Fact]
        public async Task Post_SinCampoRegistro_Devuelve400()
        {
            var id = _factory.CrearCultivo();
            var cuerpoVacio = new StringContent("{}", Encoding.UTF8, "application/json");

            var respuesta = await _client.PostAsync(Url(id), cuerpoVacio);

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
            Assert.Empty(await ObtenerHistorial(id));
        }

        [Fact]
        public async Task Post_CultivoInexistente_Devuelve404()
        {
            var respuesta = await Registrar(999999, "Día 15: Se aplicó Urea");

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }

        // ---------- GET ----------

        [Fact]
        public async Task Get_SinRegistros_Devuelve200ConListaVacia()
        {
            var id = _factory.CrearCultivo();

            var respuesta = await _client.GetAsync(Url(id));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Empty((await respuesta.Content.ReadFromJsonAsync<HistorialResponse>()).Historial);
        }

        [Fact]
        public async Task Get_DevuelveLosRegistrosEnElOrdenEnQueSeAgregaron()
        {
            var id = _factory.CrearCultivo();

            await Registrar(id, "Día 1: Se aplicó Urea");
            await Registrar(id, "Día 15: Se aplicó Cal dolomita");
            await Registrar(id, "Día 30: Se aplicó Potasio");

            Assert.Equal(
                new[] { "Día 1: Se aplicó Urea", "Día 15: Se aplicó Cal dolomita", "Día 30: Se aplicó Potasio" },
                await ObtenerHistorial(id));
        }

        [Fact]
        public async Task Get_SoloDevuelveElHistorialDeEseCultivo()
        {
            var idA = _factory.CrearCultivo();
            var idB = _factory.CrearCultivo();

            await Registrar(idA, "Día 1: Se aplicó Urea");
            await Registrar(idB, "Día 2: Se aplicó Cal");

            Assert.Equal(new[] { "Día 1: Se aplicó Urea" }, await ObtenerHistorial(idA));
            Assert.Equal(new[] { "Día 2: Se aplicó Cal" }, await ObtenerHistorial(idB));
        }

        [Fact]
        public async Task Get_CultivoInexistente_Devuelve404()
        {
            var respuesta = await _client.GetAsync(Url(999999));

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }

        [Fact] // CA-04 / RN-04: lista simple en texto, sin gráficas ni PDF
        public async Task Get_RespetaElFormatoJsonDelContrato()
        {
            var id = _factory.CrearCultivo();
            await Registrar(id, "Día 15: Se aplicó Urea");

            var respuesta = await _client.GetAsync(Url(id));
            var json = await respuesta.Content.ReadAsStringAsync();

            Assert.Equal("application/json", respuesta.Content.Headers.ContentType.MediaType);

            using var documento = JsonDocument.Parse(json);
            var raiz = documento.RootElement;

            // Solo la propiedad "historial", sin campos extra (estadísticas, gráficas, etc.)
            Assert.Single(raiz.EnumerateObject());
            var lista = raiz.GetProperty("historial");
            Assert.Equal(JsonValueKind.Array, lista.ValueKind);
            Assert.All(lista.EnumerateArray(), e => Assert.Equal(JsonValueKind.String, e.ValueKind));
        }
    }
}
