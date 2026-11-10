namespace sistema_gestion_cafetera.Core.Entities
{
    public class Usuario
    {
        // PK: id_usuario
        public int IdUsuario { get; set; }
        public string TelefonoContacto { get; set; }

        // Relación: 1 Usuario administra 0..* Fincas
        public virtual ICollection<Finca> Fincas { get; set; } = new List<Finca>();
    }
}