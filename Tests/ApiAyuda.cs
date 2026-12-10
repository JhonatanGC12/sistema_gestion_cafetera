using System.Net;
using System.Net.Http.Json;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// Atajos para preparar datos (arrange) usando la propia API, igual que lo haría un cliente real.
    /// Cada helper verifica el código esperado, así un fallo de preparación se ve claro.
    /// </summary>
    internal static class ApiAyuda
    {
        public static async Task<UsuarioResponse> CrearUsuario(HttpClient cliente, string telefono = "3001234567")
        {
            var respuesta = await cliente.PostAsJsonAsync("/api/v1/usuarios", new { telefonoContacto = telefono });
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            return await respuesta.Content.ReadFromJsonAsync<UsuarioResponse>();
        }

        public static async Task<FincaResponse> CrearFinca(
            HttpClient cliente, string nombre = "La Esmeralda", string ubicacion = "Manizales", int? idUsuario = null)
        {
            var respuesta = await cliente.PostAsJsonAsync("/api/v1/fincas", new { nombre, ubicacion, idUsuario });
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            return await respuesta.Content.ReadFromJsonAsync<FincaResponse>();
        }

        public static async Task<CultivoResponse> CrearCultivo(
            HttpClient cliente, int idFinca, string tipoCultivo = "Castillo", int edadMeses = 12, string fechaSiembra = "2025-01-15")
        {
            var respuesta = await cliente.PostAsJsonAsync(
                $"/api/v1/fincas/{idFinca}/cultivos", new { tipoCultivo, edadMeses, fechaSiembra });
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
            return await respuesta.Content.ReadFromJsonAsync<CultivoResponse>();
        }

        /// <summary>Usuario + finca + cultivo sano. Devuelve el cultivo creado.</summary>
        public static async Task<CultivoResponse> CrearCultivoCompleto(HttpClient cliente)
        {
            var usuario = await CrearUsuario(cliente);
            var finca = await CrearFinca(cliente, idUsuario: usuario.IdUsuario);
            return await CrearCultivo(cliente, finca.IdFinca);
        }
    }
}
