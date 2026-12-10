using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Application.Calendario
{
    /// <summary>Una aplicación de fertilizante ya calculada (todavía sin guardar en BD).</summary>
    public record AplicacionCalculada(DateTime Fecha, int IdInsumo, float Cantidad, int IdRegla);

    /// <summary>
    /// SDGCC-53 · Algoritmo de cálculo de fechas y cantidades (RF-02, RNF-03).
    ///
    /// Es una FUNCIÓN PURA: mismas entradas -> mismas salidas, sin reloj, sin BD, sin azar.
    /// Solo usa aritmética entera de días sobre fechas (nada de decimales acumulados), por eso
    /// el resultado es exactamente reproducible, que es lo que pide RNF-03 ("fiable
    /// matemáticamente"). El "ahora" entra como parámetro, nunca se lee aquí.
    ///
    /// Qué fertilizar y cuándo NO está escrito aquí: viene de las reglas (ReglaFertilizacion).
    /// </summary>
    public static class GeneradorCalendario
    {
        /// <param name="fechaSiembra">Fecha de siembra del cultivo (RN-01).</param>
        /// <param name="edadMeses">Edad declarada del cultivo en meses (RN-01).</param>
        /// <param name="reglas">Reglas del tipo de cultivo (el filtro por tipo lo hace quien las consulta).</param>
        /// <param name="desde">Si se indica, se omiten las aplicaciones anteriores a esta fecha.</param>
        public static List<AplicacionCalculada> Generar(
            DateTime fechaSiembra,
            int edadMeses,
            IEnumerable<ReglaFertilizacion> reglas,
            DateTime? desde = null)
        {
            var resultado = new List<AplicacionCalculada>();
            var inicio = fechaSiembra.Date;

            foreach (var regla in reglas ?? Enumerable.Empty<ReglaFertilizacion>())
            {
                // Una fila mal cargada no debe tumbar el calendario de todos: se ignora
                // (el cargador de catálogo ya la rechaza al importar, ver ReglaFertilizacionValidador).
                if (ReglaFertilizacionValidador.Validar(regla) != null) continue;
                if (!AplicaPorEdad(regla, edadMeses)) continue;

                for (var i = 0; i < regla.Repeticiones; i++)
                {
                    var fecha = inicio.AddDays(regla.DiasDesdeSiembra + i * regla.IntervaloDias);

                    if (desde.HasValue && fecha < desde.Value.Date) continue;

                    resultado.Add(new AplicacionCalculada(fecha, regla.IdInsumo, regla.CantidadAplicar, regla.IdRegla));
                }
            }

            // Orden total y estable: fecha, luego regla. Así dos corridas dan exactamente la misma lista.
            return resultado
                .OrderBy(a => a.Fecha)
                .ThenBy(a => a.IdRegla)
                .ToList();
        }

        private static bool AplicaPorEdad(ReglaFertilizacion regla, int edadMeses) =>
            edadMeses >= regla.EdadMinimaMeses
            && (!regla.EdadMaximaMeses.HasValue || edadMeses <= regla.EdadMaximaMeses.Value);
    }

    /// <summary>Reglas de integridad de una fila de ReglaFertilizacion.</summary>
    public static class ReglaFertilizacionValidador
    {
        /// <summary>Devuelve null si la regla es válida, o el motivo del rechazo.</summary>
        public static string Validar(ReglaFertilizacion regla)
        {
            if (regla == null) return "La regla es nula.";
            if (string.IsNullOrWhiteSpace(regla.TipoCultivo)) return "El tipo de cultivo es obligatorio.";
            if (regla.DiasDesdeSiembra < 0) return "DiasDesdeSiembra no puede ser negativo.";
            if (regla.Repeticiones < 1) return "Repeticiones debe ser al menos 1.";
            if (regla.Repeticiones > 1 && regla.IntervaloDias < 1) return "IntervaloDias debe ser mayor que 0 cuando hay más de una repetición.";
            if (regla.IntervaloDias < 0) return "IntervaloDias no puede ser negativo.";
            if (regla.CantidadAplicar <= 0) return "CantidadAplicar debe ser mayor que 0.";
            if (regla.EdadMinimaMeses < 0) return "EdadMinimaMeses no puede ser negativa.";
            if (regla.EdadMaximaMeses.HasValue && regla.EdadMaximaMeses.Value < regla.EdadMinimaMeses)
                return "EdadMaximaMeses no puede ser menor que EdadMinimaMeses.";
            return null;
        }
    }
}
