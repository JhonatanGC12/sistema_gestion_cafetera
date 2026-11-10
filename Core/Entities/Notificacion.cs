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
        public string EstadoEnvio { get; set; }
    }
}