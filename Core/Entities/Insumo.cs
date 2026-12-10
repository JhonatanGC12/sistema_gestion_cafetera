namespace sistema_gestion_cafetera.Core.Entities
{
    public class Insumo
    {
        // PK: id_insumo
        public int IdInsumo { get; set; }
        public string NombreDescripcion { get; set; }

        /// <summary>
        /// Unidad en la que se expresa la cantidad a aplicar (ver UnidadesMedida). El contrato
        /// devuelve "cantidad" como TEXTO (p. ej. "2.5 kg"), y el número solo no dice nada sin su unidad.
        /// Null = insumo sin unidad definida: la cantidad se muestra solo como número.
        /// </summary>
        public string UnidadMedida { get; set; }

        // Relación: 1 Insumo es utilizado en 0..* Evento_Calendario
        public virtual ICollection<EventoCalendario> EventosCalendario { get; set; } = new List<EventoCalendario>();
    }
}
