namespace sistema_gestion_cafetera.Core.DTOs.Requests
{
    /// <summary>
    /// Un aviso de estado ya interpretado, venga del formato de Meta o del formato simple
    /// de la Matriz de Pruebas (TC-NOT-002). Se identifica la notificación por
    /// IdNotificacion (formato simple) o por IdMensajeProveedor (Meta).
    /// </summary>
    public class EstadoMensajeProveedor
    {
        public int? IdNotificacion { get; set; }
        public string IdMensajeProveedor { get; set; }

        /// <summary>Ya traducido al vocabulario de EstadosNotificacion.</summary>
        public string Estado { get; set; }

        public DateTime? Fecha { get; set; }
        public string DetalleError { get; set; }
    }
}
