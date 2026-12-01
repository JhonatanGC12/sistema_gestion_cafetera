namespace sistema_gestion_cafetera.Core.DTOs.Responses
{
    /// <summary>
    /// Una aplicación del calendario. Contrato (3 strings): fechaAplicacion, insumo, cantidad.
    /// No hay campos de precio ni presupuesto (D-03, CA-02).
    /// </summary>
    public class CalendarioItemResponse
    {
        /// <summary>Fecha en formato ISO "yyyy-MM-dd".</summary>
        public string FechaAplicacion { get; set; }

        public string Insumo { get; set; }

        /// <summary>Cantidad como texto. Sin unidad: el modelo de datos aún no tiene UnidadMedida.</summary>
        public string Cantidad { get; set; }
    }
}
