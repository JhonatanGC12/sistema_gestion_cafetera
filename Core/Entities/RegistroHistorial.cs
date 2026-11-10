namespace sistema_gestion_cafetera.Core.Entities
{
    public class RegistroHistorial
    {
        // PK: id_historial
        public int IdHistorial { get; set; }

        // FK: id_cultivo
        public int IdCultivo { get; set; }
        public virtual CultivoLote Cultivo { get; set; }

        public string DescripcionTexto { get; set; }
    }
}
