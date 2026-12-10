using System.Security.Cryptography;
using System.Text;

namespace sistema_gestion_cafetera.Infrastructure.External
{
    /// <summary>
    /// Meta firma cada POST del webhook con HMAC-SHA256 del cuerpo crudo usando el "App Secret"
    /// y lo manda en la cabecera X-Hub-Signature-256: "sha256=&lt;hex&gt;".
    /// Se valida solo si WhatsApp:AppSecret está configurado (en producción).
    /// </summary>
    public static class WebhookFirma
    {
        public const string Cabecera = "X-Hub-Signature-256";

        public static string Calcular(string appSecret, string cuerpo)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(appSecret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(cuerpo ?? string.Empty));
            return "sha256=" + Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static bool EsValida(string appSecret, string cuerpo, string cabecera)
        {
            if (string.IsNullOrWhiteSpace(appSecret) || string.IsNullOrWhiteSpace(cabecera))
                return false;

            var esperada = Encoding.UTF8.GetBytes(Calcular(appSecret, cuerpo));
            var recibida = Encoding.UTF8.GetBytes(cabecera.Trim().ToLowerInvariant());

            // Comparación en tiempo constante (devuelve false si el largo difiere).
            return CryptographicOperations.FixedTimeEquals(esperada, recibida);
        }
    }
}
