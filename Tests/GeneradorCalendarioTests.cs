using sistema_gestion_cafetera.Application.Calendario;
using sistema_gestion_cafetera.Core.Entities;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// SDGCC-53 · RNF-03: el algoritmo es aritmética de días exacta y reproducible.
    /// Estas pruebas usan reglas SINTÉTICAS: verifican la matemática, no la agronomía.
    /// La validación contra el caso maestro del stakeholder va en CasoMaestroTests (SDGCC-78).
    /// </summary>
    public class GeneradorCalendarioTests
    {
        private static readonly DateTime Siembra = new DateTime(2025, 1, 15);

        private static ReglaFertilizacion Regla(
            int idRegla = 1, int idInsumo = 1, int dias = 30, int intervalo = 0, int repeticiones = 1,
            float cantidad = 2.5f, int edadMin = 0, int? edadMax = null) =>
            new ReglaFertilizacion
            {
                IdRegla = idRegla, IdInsumo = idInsumo, TipoCultivo = "Castillo",
                DiasDesdeSiembra = dias, IntervaloDias = intervalo, Repeticiones = repeticiones,
                CantidadAplicar = cantidad, EdadMinimaMeses = edadMin, EdadMaximaMeses = edadMax
            };

        [Fact]
        public void UnaSolaAplicacion_EsLaSiembraMasLosDias()
        {
            var r = GeneradorCalendario.Generar(Siembra, 12, new[] { Regla(dias: 30) });

            var a = Assert.Single(r);
            Assert.Equal(new DateTime(2025, 2, 14), a.Fecha);
            Assert.Equal(2.5f, a.Cantidad);
        }

        [Fact]
        public void AplicacionesRepetidas_SeSeparanExactamenteElIntervalo()
        {
            var r = GeneradorCalendario.Generar(Siembra, 12, new[] { Regla(dias: 0, intervalo: 90, repeticiones: 4) });

            Assert.Equal(
                new[]
                {
                    new DateTime(2025, 1, 15),
                    new DateTime(2025, 4, 15),   // +90
                    new DateTime(2025, 7, 14),   // +180
                    new DateTime(2025, 10, 12)   // +270
                },
                r.Select(a => a.Fecha).ToArray());
        }

        [Fact] // año bisiesto: 31-ene-2024 + 30 días = 1-mar-2024 (febrero tiene 29)
        public void RespetaLosAniosBisiestosYLosFinesDeMes()
        {
            var r = GeneradorCalendario.Generar(new DateTime(2024, 1, 31), 6, new[] { Regla(dias: 30) });

            Assert.Equal(new DateTime(2024, 3, 1), Assert.Single(r).Fecha);
        }

        [Fact]
        public void IgnoraLaHoraDeLaFechaDeSiembra()
        {
            var r = GeneradorCalendario.Generar(new DateTime(2025, 1, 15, 23, 59, 59), 12, new[] { Regla(dias: 1) });

            Assert.Equal(new DateTime(2025, 1, 16), Assert.Single(r).Fecha);
        }

        [Fact]
        public void ConDesde_OmiteLasAplicacionesAnteriores_PeroConservaLaDelMismoDia()
        {
            var reglas = new[] { Regla(dias: 0, intervalo: 30, repeticiones: 4) }; // 15-ene, 14-feb, 16-mar, 15-abr

            var r = GeneradorCalendario.Generar(Siembra, 12, reglas, desde: new DateTime(2025, 2, 14, 18, 0, 0));

            Assert.Equal(
                new[] { new DateTime(2025, 2, 14), new DateTime(2025, 3, 16), new DateTime(2025, 4, 15) },
                r.Select(a => a.Fecha).ToArray());
        }

        [Fact]
        public void VariasReglas_SeEntregaOrdenadoPorFecha_YPorReglaEnEmpate()
        {
            var reglas = new[]
            {
                Regla(idRegla: 2, idInsumo: 20, dias: 10),
                Regla(idRegla: 1, idInsumo: 10, dias: 10),
                Regla(idRegla: 3, idInsumo: 30, dias: 5)
            };

            var r = GeneradorCalendario.Generar(Siembra, 12, reglas);

            Assert.Equal(new[] { 30, 10, 20 }, r.Select(a => a.IdInsumo).ToArray());
        }

        [Theory]
        [InlineData(5, false)]   // por debajo del mínimo
        [InlineData(6, true)]    // límite inferior incluido
        [InlineData(24, true)]   // límite superior incluido
        [InlineData(25, false)]
        public void FiltraPorLaEdadDelCultivo(int edadMeses, bool aplica)
        {
            var r = GeneradorCalendario.Generar(Siembra, edadMeses, new[] { Regla(edadMin: 6, edadMax: 24) });

            Assert.Equal(aplica, r.Count == 1);
        }

        [Fact]
        public void SinTopeDeEdad_AplicaATodasLasEdadesDesdeElMinimo()
        {
            Assert.Single(GeneradorCalendario.Generar(Siembra, 600, new[] { Regla(edadMin: 6, edadMax: null) }));
        }

        [Fact]
        public void SinReglas_DevuelveListaVacia()
        {
            Assert.Empty(GeneradorCalendario.Generar(Siembra, 12, Array.Empty<ReglaFertilizacion>()));
            Assert.Empty(GeneradorCalendario.Generar(Siembra, 12, null));
        }

        [Fact] // RNF-03: misma entrada, exactamente la misma salida, siempre
        public void EsDeterminista()
        {
            var reglas = new[]
            {
                Regla(idRegla: 1, dias: 0, intervalo: 45, repeticiones: 6),
                Regla(idRegla: 2, idInsumo: 2, dias: 20, intervalo: 60, repeticiones: 3, cantidad: 1.25f)
            };

            var primera = GeneradorCalendario.Generar(Siembra, 12, reglas);
            var segunda = GeneradorCalendario.Generar(Siembra, 12, reglas.Reverse());

            Assert.Equal(primera, segunda); // incluso si las reglas llegan en otro orden
        }

        [Fact] // una fila mal cargada se ignora y no afecta a las demás
        public void ReglasInvalidas_SeIgnoran()
        {
            var reglas = new[]
            {
                Regla(idRegla: 1, dias: -1),                          // días negativos
                Regla(idRegla: 2, repeticiones: 3, intervalo: 0),     // repite sin intervalo
                Regla(idRegla: 3, cantidad: 0),                       // cantidad nula
                Regla(idRegla: 4, dias: 10)                           // válida
            };

            var r = GeneradorCalendario.Generar(Siembra, 12, reglas);

            Assert.Equal(4, Assert.Single(r).IdRegla);
        }

        // ---------- Validador ----------

        [Fact]
        public void Validador_AceptaUnaReglaCorrecta()
        {
            Assert.Null(ReglaFertilizacionValidador.Validar(Regla()));
        }

        [Theory]
        [InlineData("tipo", "")]
        [InlineData("dias", "-1")]
        [InlineData("repeticiones", "0")]
        [InlineData("intervalo", "0")]   // con 3 repeticiones
        [InlineData("cantidad", "0")]
        [InlineData("edades", "x")]      // máxima < mínima
        public void Validador_RechazaReglasIncorrectas(string campo, string valor)
        {
            var regla = Regla(repeticiones: campo == "intervalo" ? 3 : 1, intervalo: campo == "intervalo" ? 0 : 0);
            switch (campo)
            {
                case "tipo": regla.TipoCultivo = valor; break;
                case "dias": regla.DiasDesdeSiembra = int.Parse(valor); break;
                case "repeticiones": regla.Repeticiones = int.Parse(valor); break;
                case "cantidad": regla.CantidadAplicar = float.Parse(valor); break;
                case "edades": regla.EdadMinimaMeses = 10; regla.EdadMaximaMeses = 5; break;
            }

            Assert.NotNull(ReglaFertilizacionValidador.Validar(regla));
        }
    }
}
