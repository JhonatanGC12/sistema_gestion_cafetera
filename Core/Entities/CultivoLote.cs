namespace sistema_gestion_cafetera.Core.Entities
{
    public class CultivoLote
    {
        // PK: id_cultivo
        public int IdCultivo { get; set; }

        // FK: id_finca
        public int IdFinca { get; set; }
        public virtual Finca Finca { get; set; }

        public string TipoCultivo { get; set; }
        public int EdadCultivo { get; set; }
        public DateTime FechaSiembra { get; set; }
        public string EstadoSalud { get; set; }

        // Relaciones
        // 1 Cultivo tiene programado 0..* Evento_Calendario
        public virtual ICollection<EventoCalendario> EventosCalendario { get; set; } = new List<EventoCalendario>();

        // 1 Cultivo registra 0..* Registro_Historial
        public virtual ICollection<RegistroHistorial> RegistrosHistorial { get; set; } = new List<RegistroHistorial>();
    }
}
