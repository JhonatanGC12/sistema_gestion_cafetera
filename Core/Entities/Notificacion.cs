namespace sistema_gestion_cafetera.Core.Entities
{
    public class Notificacion
    {
        // PK: id_notificacion
        public int IdNotificacion { get; set; }

        // FK: id_evento
        public int IdEvento { get; set; }
        public virtual EventoCalendario Evento { get; set; }

        public DateTime FechaProgramada { get; set; }

        /// <summary>Ver EstadosNotificacion (Pendiente, Enviado, Entregado, Leido, Fallido).</summary>
        public string EstadoEnvio { get; set; }

        // ---- Trazabilidad del envío (SDGCC-87) ----

        /// <summary>
        /// Id que devuelve Meta al aceptar el mensaje ("wamid..."). Es la llave con la que el
        /// webhook-estado sabe a qué notificación corresponde cada confirmación.
        /// </summary>
        public string IdMensajeProveedor { get; set; }

        /// <summary>Última vez que cambió EstadoEnvio (envío o confirmación de Meta).</summary>
        public DateTime? FechaEstado { get; set; }

        /// <summary>Motivo reportado por Meta cuando EstadoEnvio = Fallido.</summary>
        public string DetalleError { get; set; }
    }
}
