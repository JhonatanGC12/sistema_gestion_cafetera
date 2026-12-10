namespace sistema_gestion_cafetera.Core.Entities
{
    public class Finca
    {
        // PK: id_finca
        public int IdFinca { get; set; }

        // FK: id_usuario
        public int IdUsuario { get; set; }
        public virtual Usuario Usuario { get; set; }

        // Datos que pide el contrato de API (POST/PUT /api/v1/fincas): "nombre" y "ubicacion".
        // En BD son opcionales (fincas creadas antes de esta columna quedan en NULL);
        // la API los exige al crear y al actualizar.
        public string Nombre { get; set; }
        public string Ubicacion { get; set; }

        // Relación: 1 Finca contiene 1..* Cultivo_Lote
        public virtual ICollection<CultivoLote> Cultivos { get; set; } = new List<CultivoLote>();
    }
}
