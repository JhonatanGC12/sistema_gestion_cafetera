namespace sistema_gestion_cafetera.Core.Entities
{
    public class EventoCalendario
    {
        // PK: id_evento
        public int IdEvento { get; set; }

        // FK: id_cultivo
        public int IdCultivo { get; set; }
        public virtual CultivoLote Cultivo { get; set; }

        // FK: id_insumo (Se usa int? asumiendo que un evento podría no requerir insumo según la cardinalidad 0..* del diagrama)
        public int? IdInsumo { get; set; }
        public virtual Insumo Insumo { get; set; }

        public DateTime FechaRecomendada { get; set; }
        public float CantidadAplicar { get; set; }

        // Relación: 1 Evento genera 1..* Notificacion
        public virtual ICollection<Notificacion> Notificaciones { get; set; } = new List<Notificacion>();
    }
}
