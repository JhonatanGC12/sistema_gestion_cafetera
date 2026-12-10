using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Infrastructure.Data;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// Matriz de Pruebas TC-FIN-001 .. TC-FIN-010 contra la API real (RF-01 / Contrato sección 1).
    /// La base se comparte entre las pruebas de la clase: ninguna asume que está vacía.
    /// </summary>
    [Collection("ApiFactory")]
    public class FincasEndpointsTests : IClassFixture<HistorialApiFactory>
    {
        private const string Url = "/api/v1/fincas";
        private readonly HttpClient _client;

        public FincasEndpointsTests(HistorialApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact] // TC-FIN-001
        public async Task Get_ListaLasFincas_200()
        {
            var finca = await ApiAyuda.CrearFinca(_client, idUsuario: (await ApiAyuda.CrearUsuario(_client)).IdUsuario);

            var respuesta = await _client.GetAsync(Url);

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var lista = await respuesta.Content.ReadFromJsonAsync<List<FincaResponse>>();
            Assert.Contains(lista, f => f.IdFinca == finca.IdFinca && f.Nombre == "La Esmeralda");
        }

        [Fact]
        public async Task Get_ConIdUsuario_SoloDevuelveLasFincasDeEseUsuario()
        {
            var dueno = await ApiAyuda.CrearUsuario(_client, "3001111111");
            var otro = await ApiAyuda.CrearUsuario(_client, "3002222222");
            var suya = await ApiAyuda.CrearFinca(_client, "Suya", "Palestina", dueno.IdUsuario);
            var ajena = await ApiAyuda.CrearFinca(_client, "Ajena", "Chinchiná", otro.IdUsuario);

            var lista = await _client.GetFromJsonAsync<List<FincaResponse>>($"{Url}?idUsuario={dueno.IdUsuario}");

            Assert.Contains(lista, f => f.IdFinca == suya.IdFinca);
            Assert.DoesNotContain(lista, f => f.IdFinca == ajena.IdFinca);
        }

        [Fact]
        public async Task Get_ConIdUsuarioInvalido_400()
        {
            var respuesta = await _client.GetAsync($"{Url}?idUsuario=0");

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact] // TC-FIN-002
        public async Task Post_DatosValidos_201_ConLocationYDatos()
        {
            var usuario = await ApiAyuda.CrearUsuario(_client);

            var respuesta = await _client.PostAsJsonAsync(Url,
                new { nombre = "La Esmeralda", ubicacion = "Manizales", idUsuario = usuario.IdUsuario });

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var finca = await respuesta.Content.ReadFromJsonAsync<FincaResponse>();
            Assert.Equal("La Esmeralda", finca.Nombre);
            Assert.Equal("Manizales", finca.Ubicacion);
            Assert.Equal(usuario.IdUsuario, finca.IdUsuario);
            Assert.EndsWith($"{Url}/{finca.IdFinca}", respuesta.Headers.Location.OriginalString);
        }

        [Fact] // el contrato NO manda idUsuario: queda a nombre del primer usuario registrado
        public async Task Post_SinIdUsuario_UsaElPrimerUsuarioRegistrado()
        {
            var usuario = await ApiAyuda.CrearUsuario(_client);

            var respuesta = await _client.PostAsJsonAsync(Url, new { nombre = "Sin dueño explícito", ubicacion = "Salamina" });

            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            var finca = await respuesta.Content.ReadFromJsonAsync<FincaResponse>();
            Assert.True(finca.IdUsuario >= 1);
            Assert.True(finca.IdUsuario <= usuario.IdUsuario);
        }

        [Theory] // TC-FIN-003
        [InlineData(@"{""nombre"": """"}")]
        [InlineData(@"{""nombre"": ""La Esmeralda""}")]
        [InlineData(@"{""ubicacion"": ""Manizales""}")]
        [InlineData(@"{""nombre"": ""   "", ""ubicacion"": ""Manizales""}")]
        [InlineData("{}")]
        public async Task Post_DatosFaltantesOInvalidos_400(string cuerpo)
        {
            var respuesta = await _client.PostAsync(Url,
                new StringContent(cuerpo, System.Text.Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact]
        public async Task Post_ConUsuarioInexistente_400()
        {
            var respuesta = await _client.PostAsJsonAsync(Url,
                new { nombre = "X", ubicacion = "Y", idUsuario = 987654 });

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact] // TC-FIN-004
        public async Task GetPorId_Existente_200()
        {
            var creada = await ApiAyuda.CrearFinca(_client, idUsuario: (await ApiAyuda.CrearUsuario(_client)).IdUsuario);

            var respuesta = await _client.GetAsync($"{Url}/{creada.IdFinca}");

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var finca = await respuesta.Content.ReadFromJsonAsync<FincaResponse>();
            Assert.Equal(creada.IdFinca, finca.IdFinca);
            Assert.Equal("La Esmeralda", finca.Nombre);
        }

        [Fact] // TC-FIN-005
        public async Task GetPorId_Inexistente_404()
        {
            var respuesta = await _client.GetAsync($"{Url}/987654");

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }

        [Fact] // TC-FIN-006
        public async Task Put_DatosValidos_200_ConLosDatosNuevos()
        {
            var creada = await ApiAyuda.CrearFinca(_client, idUsuario: (await ApiAyuda.CrearUsuario(_client)).IdUsuario);

            var respuesta = await _client.PutAsJsonAsync($"{Url}/{creada.IdFinca}",
                new { nombre = "La Esmeralda V2", ubicacion = "Palestina" });

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var actualizada = await respuesta.Content.ReadFromJsonAsync<FincaResponse>();
            Assert.Equal("La Esmeralda V2", actualizada.Nombre);
            Assert.Equal("Palestina", actualizada.Ubicacion);
            Assert.Equal(creada.IdUsuario, actualizada.IdUsuario); // el dueño se conserva

            var releida = await _client.GetFromJsonAsync<FincaResponse>($"{Url}/{creada.IdFinca}");
            Assert.Equal("La Esmeralda V2", releida.Nombre);
        }

        [Fact] // TC-FIN-007
        public async Task Put_DatosInvalidos_400()
        {
            var creada = await ApiAyuda.CrearFinca(_client, idUsuario: (await ApiAyuda.CrearUsuario(_client)).IdUsuario);

            var respuesta = await _client.PutAsJsonAsync($"{Url}/{creada.IdFinca}", new { nombre = "" });

            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact] // TC-FIN-008
        public async Task Put_Inexistente_404()
        {
            var respuesta = await _client.PutAsJsonAsync($"{Url}/987654", new { nombre = "Finca X", ubicacion = "Y" });

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }

        [Fact] // TC-FIN-009
        public async Task Delete_Existente_204_YYaNoSePuedeConsultar()
        {
            var creada = await ApiAyuda.CrearFinca(_client, idUsuario: (await ApiAyuda.CrearUsuario(_client)).IdUsuario);

            var respuesta = await _client.DeleteAsync($"{Url}/{creada.IdFinca}");

            Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{creada.IdFinca}")).StatusCode);
        }

        [Fact] // TC-FIN-010
        public async Task Delete_Inexistente_404()
        {
            var respuesta = await _client.DeleteAsync($"{Url}/987654");

            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }

        [Fact] // la FK es ON DELETE CASCADE: borrar la finca borra sus cultivos
        public async Task Delete_BorraTambienLosCultivosDeLaFinca()
        {
            var finca = await ApiAyuda.CrearFinca(_client, idUsuario: (await ApiAyuda.CrearUsuario(_client)).IdUsuario);
            var cultivo = await ApiAyuda.CrearCultivo(_client, finca.IdFinca);

            await _client.DeleteAsync($"{Url}/{finca.IdFinca}");

            Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/v1/cultivos/{cultivo.IdCultivo}")).StatusCode);
        }
    }

    /// <summary>Caso que necesita una base SIN usuarios, por eso va aparte y con BD propia.</summary>
    public class FincaServiceSinUsuariosTests : IDisposable
    {
        private readonly BaseDeDatosDePrueba _bd = new BaseDeDatosDePrueba();

        public void Dispose() => _bd.Dispose();

        [Fact]
        public async Task Crear_SinIdUsuario_YSinUsuariosRegistrados_DaErrorDeValidacionClaro()
        {
            using var db = _bd.CrearContexto();
            var servicio = new FincaService(new FincaRepository(db), new UsuarioRepository(db));

            var resultado = await servicio.CrearAsync(new FincaRequest { Nombre = "X", Ubicacion = "Y" });

            Assert.False(resultado.Exito);
            Assert.Equal(TipoError.Validacion, resultado.Error);
            Assert.Contains("usuarios", resultado.Mensaje);
        }
    }
}
