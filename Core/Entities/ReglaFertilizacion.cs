namespace sistema_gestion_cafetera.Core.Entities
{
    /// <summary>
    /// SDGCC-56: DÓNDE VIVEN las reglas de fertilización. El calendario no se "programa" a mano:
    /// se calcula leyendo estas filas, así cuando el stakeholder entregue el caso de prueba maestro
    /// (SDGCC-55) Datos solo cambia filas (JSON de catálogo), no código.
    ///
    /// Una regla dice: "a los cultivos de TipoCultivo, aplicar Insumo en CantidadAplicar,
    /// la primera vez DiasDesdeSiembra después de la siembra, y repetir cada IntervaloDias
    /// hasta Repeticiones aplicaciones en total".
    /// </summary>
    public class ReglaFertilizacion
    {
        public int IdRegla { get; set; }

        /// <summary>Tipo de cultivo al que aplica (p. ej. "Castillo"). Sin distinguir mayúsculas.</summary>
        public string TipoCultivo { get; set; }

        public int IdInsumo { get; set; }
        public virtual Insumo Insumo { get; set; }

        /// <summary>
        /// Edad (en meses, la declarada al registrar el cultivo: RN-01) desde la cual aplica la regla. 0 = sin mínimo.
        /// Permite reglas distintas para cultivos jóvenes y adultos con los mismos 3 datos obligatorios.
        /// </summary>
        public int EdadMinimaMeses { get; set; }

        /// <summary>Edad máxima (inclusive) en meses a la que aplica la regla. Null = sin tope.</summary>
        public int? EdadMaximaMeses { get; set; }

        /// <summary>Días entre la fecha de siembra y la primera aplicación (>= 0).</summary>
        public int DiasDesdeSiembra { get; set; }

        /// <summary>Días entre aplicaciones sucesivas. Obligatorio (> 0) si Repeticiones > 1.</summary>
        public int IntervaloDias { get; set; }

        /// <summary>Número total de aplicaciones (>= 1). 1 = una sola vez.</summary>
        public int Repeticiones { get; set; } = 1;

        /// <summary>Cantidad por aplicación, en la UnidadMedida del insumo.</summary>
        public float CantidadAplicar { get; set; }
    }
}
