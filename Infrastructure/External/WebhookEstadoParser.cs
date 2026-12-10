using System.Text.Json;
using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Requests;

namespace sistema_gestion_cafetera.Infrastructure.External
{
    public enum FormatoWebhook
    {
        /// <summary>Sin cuerpo (el contrato dice "Request Body: N/A").</summary>
        Vacio,
        /// <summary>Payload de Meta: { "entry": [ { "changes": [ { "value": { "statuses": [...] } } ] } ] }.</summary>
        Meta,
        /// <summary>Formato de la Matriz de Pruebas TC-NOT-002: { "idNotificacion": "123", "estado": "Entregado" }.</summary>
        Simple,
        Invalido
    }

    public class AnalisisWebhook
    {
        public FormatoWebhook Formato { get; set; }
        public List<EstadoMensajeProveedor> Estados { get; set; } = new List<EstadoMensajeProveedor>();
        public string Error { get; set; }
    }

    /// <summary>
    /// Interpreta el cuerpo de POST /notificaciones/webhook-estado. Es una función pura
    /// (texto -> resultado): no toca la BD ni la red, así se prueba sin infraestructura.
    /// </summary>
    public static class WebhookEstadoParser
    {
        public static AnalisisWebhook Analizar(string cuerpo)
        {
            if (string.IsNullOrWhiteSpace(cuerpo))
                return new AnalisisWebhook { Formato = FormatoWebhook.Vacio };

            JsonDocument documento;
            try
            {
                documento = JsonDocument.Parse(cuerpo);
            }
            catch (JsonException)
            {
                return Invalido("El cuerpo no es un JSON válido.");
            }

            using (documento)
            {
                var raiz = documento.RootElement;
                if (raiz.ValueKind != JsonValueKind.Object)
                    return Invalido("El cuerpo debe ser un objeto JSON.");

                if (raiz.TryGetProperty("entry", out var entradas))
                    return AnalizarMeta(entradas);

                if (raiz.TryGetProperty("idNotificacion", out _) || raiz.TryGetProperty("estado", out _))
                    return AnalizarSimple(raiz);

                return Invalido("Cuerpo no reconocido: se esperaba el formato de Meta o {\"idNotificacion\", \"estado\"}.");
            }
        }

        private static AnalisisWebhook AnalizarMeta(JsonElement entradas)
        {
            var analisis = new AnalisisWebhook { Formato = FormatoWebhook.Meta };
            if (entradas.ValueKind != JsonValueKind.Array)
                return analisis;

            foreach (var entrada in entradas.EnumerateArray())
            {
                if (entrada.ValueKind != JsonValueKind.Object
                    || !entrada.TryGetProperty("changes", out var cambios)
                    || cambios.ValueKind != JsonValueKind.Array)
                    continue;

                foreach (var cambio in cambios.EnumerateArray())
                {
                    if (cambio.ValueKind != JsonValueKind.Object
                        || !cambio.TryGetProperty("value", out var valor)
                        || valor.ValueKind != JsonValueKind.Object
                        || !valor.TryGetProperty("statuses", out var avisos)
                        || avisos.ValueKind != JsonValueKind.Array)
                        continue;

                    foreach (var aviso in avisos.EnumerateArray())
                    {
                        if (aviso.ValueKind != JsonValueKind.Object) continue;

                        var idMensaje = Texto(aviso, "id");
                        var estado = EstadosNotificacion.DesdeProveedor(Texto(aviso, "status"));

                        // Estados que no manejamos (p. ej. "deleted") o avisos sin id se ignoran.
                        if (string.IsNullOrWhiteSpace(idMensaje) || estado == null) continue;

                        analisis.Estados.Add(new EstadoMensajeProveedor
                        {
                            IdMensajeProveedor = idMensaje,
                            Estado = estado,
                            Fecha = FechaUnix(Texto(aviso, "timestamp")),
                            DetalleError = ErrorDe(aviso)
                        });
                    }
                }
            }

            return analisis;
        }

        private static AnalisisWebhook AnalizarSimple(JsonElement raiz)
        {
            if (!int.TryParse(Texto(raiz, "idNotificacion"), out var id) || id <= 0)
                return Invalido("idNotificacion es obligatorio y debe ser un número positivo.");

            var estado = Canonico(Texto(raiz, "estado"));
            if (estado == null)
                return Invalido($"estado inválido. Valores permitidos: {string.Join(", ", EstadosNotificacion.Todos)}.");

            return new AnalisisWebhook
            {
                Formato = FormatoWebhook.Simple,
                Estados = { new EstadoMensajeProveedor { IdNotificacion = id, Estado = estado } }
            };
        }

        /// <summary>Acepta "entregado", "Leído", etc. y devuelve el valor oficial del vocabulario.</summary>
        private static string Canonico(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            var limpio = texto.Trim().Replace('í', 'i').Replace('Í', 'I');
            return EstadosNotificacion.Todos.FirstOrDefault(e => string.Equals(e, limpio, StringComparison.OrdinalIgnoreCase));
        }

        private static string ErrorDe(JsonElement aviso)
        {
            if (aviso.TryGetProperty("errors", out var errores)
                && errores.ValueKind == JsonValueKind.Array
                && errores.GetArrayLength() > 0
                && errores[0].ValueKind == JsonValueKind.Object)
            {
                var primero = errores[0];
                return Texto(primero, "title") ?? Texto(primero, "message");
            }
            return null;
        }

        private static DateTime? FechaUnix(string segundos)
        {
            if (!long.TryParse(segundos, out var s)) return null;
            try { return DateTimeOffset.FromUnixTimeSeconds(s).LocalDateTime; }
            catch (ArgumentOutOfRangeException) { return null; }
        }

        private static string Texto(JsonElement objeto, string propiedad)
        {
            if (!objeto.TryGetProperty(propiedad, out var valor)) return null;
            return valor.ValueKind switch
            {
                JsonValueKind.String => valor.GetString(),
                JsonValueKind.Number => valor.GetRawText(),
                _ => null
            };
        }

        private static AnalisisWebhook Invalido(string error) =>
            new AnalisisWebhook { Formato = FormatoWebhook.Invalido, Error = error };
    }
}
