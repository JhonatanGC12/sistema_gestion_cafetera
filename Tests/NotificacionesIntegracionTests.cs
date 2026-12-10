using System.Net;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// Pruebas con la aplicación REAL (Program.cs, inyección de dependencias incluida).
    /// Las pruebas unitarias de NotificacionService arman el servicio a mano y por eso no
    /// detectaron que INotificacionService no estaba registrado en Program.cs.
    /// </summary>
    [Collection("ApiFactory")]
    public class NotificacionesIntegracionTests : IClassFixture<HistorialApiFactory>
    {
        private readonly HttpClient _client;

        public NotificacionesIntegracionTests(HistorialApiFactory factory)
        {
            _client = factory.CreateClient();
        }

        [Fact] // CP-10 con la app real: sin notificaciones vencidas responde 202, no 500
        public async Task Despachar_ConLaAppReal_Devuelve202()
        {
            var respuesta = await _client.PostAsync("/api/v1/notificaciones/despachar", null);

            Assert.Equal(HttpStatusCode.Accepted, respuesta.StatusCode);
        }
    }
}
