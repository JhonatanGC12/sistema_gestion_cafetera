namespace sistema_gestion_cafetera.Core.Common
{
    /// <summary>
    /// Vocabulario cerrado de Notificacion.EstadoEnvio (SDGCC-87).
    /// El modelo de datos del taller solo decía "Pendiente/Enviado"; para poder cumplir
    /// POST /notificaciones/webhook-estado ("verificar si el caficultor recibió la alerta")
    /// se amplía con los estados que reporta Meta, en este orden de avance:
    ///
    ///   Pendiente -> Enviado -> Entregado -> Leido        (Fallido: Meta no pudo entregarla)
    ///
    /// Solo "Pendiente" se reintenta en el siguiente despacho. "Fallido" NO se reintenta sola
    /// (evita reenviar sin fin a un número inválido); se corrige el teléfono y se reprograma.
    /// </summary>
    public static class EstadosNotificacion
    {
        public const string Pendiente = "Pendiente";
        public const string Enviado = "Enviado";
        public const string Entregado = "Entregado";
        public const string Leido = "Leido";
        public const string Fallido = "Fallido";

        public static readonly IReadOnlyList<string> Todos =
            new[] { Pendiente, Enviado, Entregado, Leido, Fallido };

        public static bool EsValido(string estado) =>
            estado != null && Todos.Contains(estado);

        /// <summary>
        /// Traduce el "status" de Meta (sent / delivered / read / failed) a nuestro vocabulario.
        /// Devuelve null si Meta manda un estado que no manejamos (se ignora, no es un error).
        /// </summary>
        public static string DesdeProveedor(string estadoMeta) =>
            estadoMeta?.Trim().ToLowerInvariant() switch
            {
                "sent" => Enviado,
                "delivered" => Entregado,
                "read" => Leido,
                "failed" => Fallido,
                _ => null
            };

        /// <summary>
        /// Los avisos de Meta pueden llegar desordenados (p. ej. "read" antes que "delivered").
        /// Un estado solo se aplica si avanza; Fallido solo aplica si todavía no se entregó.
        /// </summary>
        public static bool PuedeCambiar(string actual, string nuevo)
        {
            if (!EsValido(nuevo)) return false;
            if (nuevo == actual) return false;
            if (actual == Fallido) return nuevo == Entregado || nuevo == Leido; // Meta corrige un falso fallo
            if (nuevo == Fallido) return actual == Pendiente || actual == Enviado;
            return Rango(nuevo) > Rango(actual);
        }

        private static int Rango(string estado) => estado switch
        {
            Pendiente => 0,
            Enviado => 1,
            Entregado => 2,
            Leido => 3,
            _ => -1
        };
    }
}
