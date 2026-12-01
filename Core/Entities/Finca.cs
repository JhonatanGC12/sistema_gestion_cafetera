namespace sistema_gestion_cafetera.Core.Entities
{
    public class Finca
    {
        // PK: id_finca
        public int IdFinca { get; set; }

        // FK: id_usuario
        public int IdUsuario { get; set; }
        public virtual Usuario Usuario { get; set; }

        // Relación: 1 Finca contiene 1..* Cultivo_Lote
        public virtual ICollection<CultivoLote> Cultivos { get; set; } = new List<CultivoLote>();
    }
}