namespace sistema_gestion_cafetera.Core.Common
{
    /// <summary>
    /// Unidades permitidas para Insumo.UnidadMedida (SDGCC-57). PROPUESTA de Datos: la lista
    /// final la confirma el stakeholder; agregar una unidad es agregar una línea aquí y en Todas.
    /// </summary>
    public static class UnidadesMedida
    {
        public const string Kilogramos = "kg";
        public const string Gramos = "g";
        public const string Litros = "L";
        public const string Mililitros = "mL";
        public const string Bultos = "bulto";

        public static readonly IReadOnlyList<string> Todas =
            new[] { Kilogramos, Gramos, Litros, Mililitros, Bultos };

        public static bool EsValida(string unidad) =>
            !string.IsNullOrWhiteSpace(unidad) && Todas.Contains(unidad.Trim());

        /// <summary>"2.5" + "kg" -> "2.5 kg"; sin unidad -> "2.5". Siempre con punto decimal.</summary>
        public static string FormatearCantidad(float cantidad, string unidad)
        {
            var numero = cantidad.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return string.IsNullOrWhiteSpace(unidad) ? numero : $"{numero} {unidad.Trim()}";
        }
    }
}
