using Microsoft.Extensions.Configuration;
using sistema_gestion_cafetera.Infrastructure.External;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>SDGCC-88/89: pieza externa (WhatsApp) y firma del webhook, sin llamar a Meta.</summary>
    public class WhatsAppYFirmaTests
    {
        private static IConfiguration Config(params (string clave, string valor)[] pares) =>
            new ConfigurationBuilder()
                .AddInMemoryCollection(pares.ToDictionary(p => p.clave, p => p.valor))
                .Build();

        // ---------- Firma X-Hub-Signature-256 ----------

        [Fact] // vector calculado aparte con HMAC-SHA256("secreto-de-prueba", "hola")
        public void Calcular_CoincideConElVectorConocido()
        {
            Assert.Equal(
                "sha256=18c0f924196afe915e47907b383d1ab633bd0336e81b86415ab27b93f7ec4fb3",
                WebhookFirma.Calcular("secreto-de-prueba", "hola"));
        }

        [Fact]
        public void EsValida_ConLaFirmaCorrecta()
        {
            var firma = WebhookFirma.Calcular("secreto-de-prueba", "hola");

            Assert.True(WebhookFirma.EsValida("secreto-de-prueba", "hola", firma));
            Assert.True(WebhookFirma.EsValida("secreto-de-prueba", "hola", firma.ToUpperInvariant().Replace("SHA256=", "sha256=")));
        }

        [Theory]
        [InlineData("secreto-de-prueba", "hola!", "sha256=18c0f924196afe915e47907b383d1ab633bd0336e81b86415ab27b93f7ec4fb3")] // cuerpo alterado
        [InlineData("otro-secreto", "hola", "sha256=18c0f924196afe915e47907b383d1ab633bd0336e81b86415ab27b93f7ec4fb3")]      // secreto distinto
        [InlineData("secreto-de-prueba", "hola", "")]
        [InlineData("secreto-de-prueba", "hola", null)]
        [InlineData("secreto-de-prueba", "hola", "sha256=abc")]
        [InlineData("", "hola", "sha256=18c0f924196afe915e47907b383d1ab633bd0336e81b86415ab27b93f7ec4fb3")]                 // sin secreto
        public void EsValida_RechazaFirmasIncorrectas(string secreto, string cuerpo, string cabecera)
        {
            Assert.False(WebhookFirma.EsValida(secreto, cuerpo, cabecera));
        }

        // ---------- Id del mensaje de Meta ----------

        [Fact]
        public void ExtraerIdMensaje_LeeElWamid()
        {
            var json = @"{""messaging_product"":""whatsapp"",""contacts"":[{""input"":""57300"",""wa_id"":""57300""}],""messages"":[{""id"":""wamid.HBgM123""}]}";

            Assert.Equal("wamid.HBgM123", WhatsAppService.ExtraerIdMensaje(json));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("no es json")]
        [InlineData(@"{""messages"":[]}")]
        [InlineData(@"{""otra"":1}")]
        public void ExtraerIdMensaje_SinId_DevuelveNull(string json)
        {
            Assert.Null(WhatsAppService.ExtraerIdMensaje(json));
        }

        // ---------- Verificación del webhook (GET) ----------

        [Fact]
        public void VerificarToken_ConTokenCorrecto_EsTrue()
        {
            var servicio = new WhatsAppService(new HttpClient(), Config(("WhatsApp:WebhookVerifyToken", "abc123")));

            Assert.True(servicio.VerificarTokenWebhook("subscribe", "abc123"));
        }

        [Theory]
        [InlineData("subscribe", "otro")]
        [InlineData("unsubscribe", "abc123")]
        [InlineData("subscribe", "")]
        [InlineData("subscribe", null)]
        public void VerificarToken_ConDatosIncorrectos_EsFalse(string modo, string token)
        {
            var servicio = new WhatsAppService(new HttpClient(), Config(("WhatsApp:WebhookVerifyToken", "abc123")));

            Assert.False(servicio.VerificarTokenWebhook(modo, token));
        }

        [Fact] // antes: null == null -> cualquiera podía "verificar" un webhook sin token configurado
        public void VerificarToken_SinTokenConfigurado_NuncaVerifica()
        {
            var servicio = new WhatsAppService(new HttpClient(), Config(("WhatsApp:WebhookVerifyToken", "")));

            Assert.False(servicio.VerificarTokenWebhook("subscribe", ""));
            Assert.False(servicio.VerificarTokenWebhook("subscribe", null));
        }

        [Fact] // .env con "WhatsApp__ApiUrl=" vacío no debe tumbar la creación del servicio
        public void Constructor_ConApiUrlVacia_UsaLaUrlPorDefecto()
        {
            var cliente = new HttpClient();

            _ = new WhatsAppService(cliente, Config(("WhatsApp:ApiUrl", ""), ("WhatsApp:AccessToken", "")));

            Assert.Equal("https://graph.facebook.com/v20.0/", cliente.BaseAddress.ToString());
            Assert.Null(cliente.DefaultRequestHeaders.Authorization);
        }
    }
}
