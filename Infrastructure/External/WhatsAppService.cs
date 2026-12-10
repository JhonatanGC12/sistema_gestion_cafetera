using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using sistema_gestion_cafetera.Core.Interfaces;

namespace sistema_gestion_cafetera.Infrastructure.External
{
    public class WhatsAppService : IWhatsAppService
    {
        private const string UrlPorDefecto = "https://graph.facebook.com/v20.0/";

        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public WhatsAppService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;

            // Configurar el cliente HTTP con la URL base y el Token de autorización.
            // Si .env trae "WhatsApp__ApiUrl=" vacío, la variable de entorno pisa a appsettings.json
            // y new Uri("") lanzaría excepción al resolver el servicio: se usa la URL por defecto.
            var apiUrl = _configuration["WhatsApp:ApiUrl"];
            if (string.IsNullOrWhiteSpace(apiUrl))
                apiUrl = UrlPorDefecto;
            if (!apiUrl.EndsWith("/"))
                apiUrl += "/";
            _httpClient.BaseAddress = new Uri(apiUrl);

            var token = _configuration["WhatsApp:AccessToken"];
            if (!string.IsNullOrWhiteSpace(token))
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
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