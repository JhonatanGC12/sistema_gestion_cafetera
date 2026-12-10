using System.Net;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// SDGCC-74: la interfaz web de wwwroot la sirve la propia API y no estorba a los endpoints.
    /// </summary>
    [Collection("ApiFactory")]
    public class InterfazWebTests : IClassFixture<HistorialApiFactory>
    {
        private readonly HttpClient _client;

        public InterfazWebTests(HistorialApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact]
        public async Task Raiz_DevuelveLaPaginaPrincipal()
        {
            var respuesta = await _client.GetAsync("/");

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Equal("text/html", respuesta.Content.Headers.ContentType?.MediaType);
            var html = await respuesta.Content.ReadAsStringAsync();
            Assert.Contains("Guía Cafetera", html);
            Assert.Contains("app.js", html);
            Assert.Contains("logica.js", html);
        }

        [Theory]
        [InlineData("/estilos.css", "css")]
        [InlineData("/logica.js", "javascript")]
        [InlineData("/app.js", "javascript")]
        public async Task ArchivosEstaticos_SeSirvenConSuTipo(string ruta, string tipo)
        {
            var respuesta = await _client.GetAsync(ruta);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Contains(tipo, respuesta.Content.Headers.ContentType?.MediaType);
            Assert.NotEmpty(await respuesta.Content.ReadAsStringAsync());
        }

        [Fact]
        public async Task LaApiSigueRespondiendoJson()
        {
            var respuesta = await _client.GetAsync("/api/v1/fincas");

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            Assert.Equal("application/json", respuesta.Content.Headers.ContentType?.MediaType);
        }

        [Fact]
        public async Task RutaDeApiInexistente_SigueSiendo404()
        {
            var respuesta = await _client.GetAsync("/api/v1/noexiste");

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }
    }
}
