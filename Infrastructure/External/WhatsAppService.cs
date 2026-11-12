using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Infrastructure.External
{
    public class WhatsAppService : IWhatsAppService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public WhatsAppService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;

            // Configurar el cliente HTTP con la URL base y el Token de autorización
            _httpClient.BaseAddress = new Uri(_configuration["WhatsApp:ApiUrl"]);
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _configuration["WhatsApp:AccessToken"]);
        }

        public async Task<bool> EnviarMensajeTextoAsync(string numeroDestino, string mensaje)
        {
            var phoneNumberId = _configuration["WhatsApp:PhoneNumberId"];
            var url = $"{phoneNumberId}/messages";

            var payload = new
            {
                messaging_product = "whatsapp",
                to = numeroDestino,
                type = "text",
                text = new { body = mensaje }
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);

            // Si la petición a Meta falla, leemos el JSON del error y lo lanzamos
            if (!response.IsSuccessStatusCode)
            {
                var errorDeMeta = await response.Content.ReadAsStringAsync();
                throw new Exception(errorDeMeta);
            }

            return true;
        }

        public async Task<bool> EnviarPlantillaAsync(string numeroDestino, string nombrePlantilla, string idioma = "es")
        {
            var phoneNumberId = _configuration["WhatsApp:PhoneNumberId"];
            var url = $"{phoneNumberId}/messages";

            var payload = new
            {
                messaging_product = "whatsapp",
                to = numeroDestino,
                type = "template",
                template = new
                {
                    name = nombrePlantilla,
                    language = new { code = idioma }
                }
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);

            return response.IsSuccessStatusCode;
        }

        public bool VerificarTokenWebhook(string mode, string token)
        {
            var verifyToken = _configuration["WhatsApp:WebhookVerifyToken"];
            return mode == "subscribe" && token == verifyToken;
        }
    }
}