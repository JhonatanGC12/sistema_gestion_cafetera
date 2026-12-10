using System.Net;
using System.Net.Http.Json;
using System.Text;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// Matriz de Pruebas TC-CUL-001 .. TC-CUL-010 contra la API real (RF-01 / Contrato sección 2).
    /// </summary>
    [Collection("ApiFactory")]
    public class CultivosEndpointsTests : IClassFixture<HistorialApiFactory>
    {
        private readonly HttpClient _client;

        public CultivosEndpointsTests(HistorialApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        private static string UrlCultivos(int idFinca) => $"/api/v1/fincas/{idFinca}/cultivos";
        private static string UrlCultivo(int idCultivo) => $"/api/v1/cultivos/{idCultivo}";

        private async Task<FincaResponse> NuevaFinca() =>
            await ApiAyuda.CrearFinca(_client, idUsuario: (await ApiAyuda.CrearUsuario(_client)).IdUsuario);

        private static StringContent Json(string texto) => new StringContent(texto, Encoding.UTF8, "application/json");

        [Fact] // TC-CUL-001
        public async Task GetListaPorFinca_200_SoloConLosCultivosDeEsaFinca()
        {
            var finca = await NuevaFinca();
            var otra = await NuevaFinca();
            var c1 = await ApiAyuda.CrearCultivo(_client, finca.IdFinca, "Castillo");
            var c2 = await ApiAyuda.CrearCultivo(_client, finca.IdFinca, "Caturra");
            await ApiAyuda.CrearCultivo(_client, otra.IdFinca, "Colombia");

            var respuesta = await _client.GetAsync(UrlCultivos(finca.IdFinca));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var lista = await respuesta.Content.ReadFromJsonAsync<List<CultivoResponse>>();
            Assert.Equal(new[] { c1.IdCultivo, c2.IdCultivo }, lista.Select(c => c.IdCultivo).ToArray());
        }

        [Fact] // TC-CUL-001: "La finca debe existir"
        public async Task GetListaPorFinca_FincaInexistente_404()
        {
            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(UrlCultivos(987654))).StatusCode);
        }

        [Fact] // TC-CUL-002
        public async Task Post_TresDatosObligatorios_201_ConEstadoSano_YLocation()
        {
            var finca = await NuevaFinca();

            var respuesta = await _client.PostAsJsonAsync(UrlCultivos(finca.IdFinca),
                new { tipoCultivo = "Castillo", edadMeses = 12, fechaSiembra = "2025-01-15" });

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var cultivo = await respuesta.Content.ReadFromJsonAsync<CultivoResponse>();
            Assert.Equal("Castillo", cultivo.TipoCultivo);
            Assert.Equal(12, cultivo.EdadMeses);
            Assert.Equal(new DateTime(2025, 1, 15), cultivo.FechaSiembra);
            Assert.Equal("Sano", cultivo.EstadoSalud); // D-02
            Assert.EndsWith(UrlCultivo(cultivo.IdCultivo), respuesta.Headers.Location.OriginalString);
        }

        [Theory] // TC-CUL-003 / CA-01: sin los 3 datos no se registra
        [InlineData(@"{""tipoCultivo"": ""Castillo"", ""edadMeses"": 12}")]
        [InlineData(@"{""tipoCultivo"": ""Castillo"", ""fechaSiembra"": ""2025-01-15""}")]
        [InlineData(@"{""edadMeses"": 12, ""fechaSiembra"": ""2025-01-15""}")]
        [InlineData(@"{""tipoCultivo"": """", ""edadMeses"": 12, ""fechaSiembra"": ""2025-01-15""}")]
        [InlineData(@"{""tipoCultivo"": ""Castillo"", ""edadMeses"": -1, ""fechaSiembra"": ""2025-01-15""}")]
        [InlineData("{}")]
        public async Task Post_FaltanDatosOSonInvalidos_400(string cuerpo)
        {
            var finca = await NuevaFinca();

            var respuesta = await _client.PostAsync(UrlCultivos(finca.IdFinca), Json(cuerpo));

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact]
        public async Task Post_FechaDeSiembraFutura_400()
        {
            var finca = await NuevaFinca();
            const string futura = "2099-01-01"; // fecha fija: no depende del día en que corra la prueba

            var respuesta = await _client.PostAsJsonAsync(UrlCultivos(finca.IdFinca),
                new { tipoCultivo = "Castillo", edadMeses = 0, fechaSiembra = futura });

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact]
        public async Task Post_FincaInexistente_404()
        {
            var respuesta = await _client.PostAsJsonAsync(UrlCultivos(987654),
                new { tipoCultivo = "Castillo", edadMeses = 12, fechaSiembra = "2025-01-15" });

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }

        [Fact] // TC-CUL-004
        public async Task GetPorId_Existente_200()
        {
            var creado = await ApiAyuda.CrearCultivoCompleto(_client);

            var respuesta = await _client.GetAsync(UrlCultivo(creado.IdCultivo));

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var cultivo = await respuesta.Content.ReadFromJsonAsync<CultivoResponse>();
            Assert.Equal(creado.IdCultivo, cultivo.IdCultivo);
            Assert.Equal(creado.IdFinca, cultivo.IdFinca);
            Assert.Equal("Castillo", cultivo.TipoCultivo);
        }

        [Fact] // TC-CUL-005
        public async Task GetPorId_Inexistente_404()
        {
            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(UrlCultivo(987654))).StatusCode);
        }

        [Fact] // TC-CUL-006
        public async Task Put_DatosValidos_200_YSePersisten()
        {
            var creado = await ApiAyuda.CrearCultivoCompleto(_client);

            var respuesta = await _client.PutAsJsonAsync(UrlCultivo(creado.IdCultivo),
                new { tipoCultivo = "Caturra", edadMeses = 14, fechaSiembra = "2025-01-15" });

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var releido = await _client.GetFromJsonAsync<CultivoResponse>(UrlCultivo(creado.IdCultivo));
            Assert.Equal("Caturra", releido.TipoCultivo);
            Assert.Equal(14, releido.EdadMeses);
            Assert.Equal("Sano", releido.EstadoSalud);
            Assert.Equal(creado.IdFinca, releido.IdFinca);
        }

        [Theory] // TC-CUL-007
        [InlineData(@"{""edadMeses"": -5}")]
        [InlineData(@"{""tipoCultivo"": ""Caturra"", ""edadMeses"": -5, ""fechaSiembra"": ""2025-01-15""}")]
        [InlineData(@"{""tipoCultivo"": """", ""edadMeses"": 14, ""fechaSiembra"": ""2025-01-15""}")]
        public async Task Put_PayloadInvalido_400(string cuerpo)
        {
            var creado = await ApiAyuda.CrearCultivoCompleto(_client);

            var respuesta = await _client.PutAsync(UrlCultivo(creado.IdCultivo), Json(cuerpo));

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact] // TC-CUL-008
        public async Task Put_Inexistente_404()
        {
            var respuesta = await _client.PutAsJsonAsync(UrlCultivo(987654),
                new { tipoCultivo = "Caturra", edadMeses = 14, fechaSiembra = "2025-01-15" });

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }

        [Fact] // TC-CUL-009
        public async Task Delete_Existente_204_YYaNoSePuedeConsultar()
        {
            var creado = await ApiAyuda.CrearCultivoCompleto(_client);

            var respuesta = await _client.DeleteAsync(UrlCultivo(creado.IdCultivo));

            Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(UrlCultivo(creado.IdCultivo))).StatusCode);
        }

        [Fact] // TC-CUL-010
        public async Task Delete_Inexistente_404()
        {
            Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync(UrlCultivo(987654))).StatusCode);
        }
    }
}
