namespace sistema_gestion_cafetera.Core.Common
{
    /// <summary>
    /// Vocabulario de CultivoLote.EstadoSalud (SDGCC-59). PROPUESTA de Datos, a confirmar con el stakeholder.
    /// MVP (D-02): solo se registran cultivos "Sano" y solo ellos reciben calendario (contrato: "estar sano").
    /// "Enfermo" existe para poder reconocer y rechazar el caso (CP-08); no hay módulo de enfermedades.
    /// </summary>
    public static class EstadosSalud
    {
        public const string Sano = "Sano";
        public const string Enfermo = "Enfermo";

        public static readonly IReadOnlyList<string> Todos = new[] { Sano, Enfermo };

        public static bool EsValido(string estado) =>
            estado != null && Todos.Any(e => string.Equals(e, estado.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>Comparación tolerante a mayúsculas: "sano", "SANO" y " Sano " cuentan como sano.</summary>
        public static bool EsSano(string estado) =>
            estado != null && string.Equals(estado.Trim(), Sano, StringComparison.OrdinalIgnoreCase);
    }
}
