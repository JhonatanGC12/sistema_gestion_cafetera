namespace sistema_gestion_cafetera.Core.Entities
{
    public class Insumo
    {
        // PK: id_insumo
        public int IdInsumo { get; set; }
        public string NombreDescripcion { get; set; }

        // Relación: 1 Insumo es utilizado en 0..* Evento_Calendario
        public virtual ICollection<EventoCalendario> EventosCalendario { get; set; } = new List<EventoCalendario>();
    }
}
