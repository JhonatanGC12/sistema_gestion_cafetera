using System.ComponentModel.DataAnnotations;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// SDGCC-64: pruebas que no dependen de la fecha real ni del azar (necesario para CI).
    /// "Hoy" entra por un reloj fijo; ninguna prueba nueva debe leer DateTime.Now / DateTime.Today.
    /// </summary>
    public class DeterminismoTests
    {
        private static readonly DateTime Hoy = new DateTime(2026, 3, 10);

        private static List<ValidationResult> Validar(RegistrarCultivoRequest request, TimeProvider reloj)
        {
            var servicios = new ServiciosDePrueba(reloj);
            var contexto = new ValidationContext(request, servicios, null);
            var resultados = new List<ValidationResult>();
            Validator.TryValidateObject(request, contexto, resultados, validateAllProperties: true);
            return resultados;
        }

        private static RegistrarCultivoRequest Cultivo(DateTime siembra) => new RegistrarCultivoRequest
        {
            TipoCultivo = "Castillo",
            EdadMeses = 12,
            FechaSiembra = siembra
        };

        [Fact]
        public void SiembraDeHoy_EsValida()
        {
            Assert.Empty(Validar(Cultivo(Hoy), new RelojFijo(Hoy)));
        }

        [Fact]
        public void SiembraDeManana_EsInvalida_SegunElRelojInyectado()
        {
            var errores = Validar(Cultivo(Hoy.AddDays(1)), new RelojFijo(Hoy));

            var error = Assert.Single(errores);
            Assert.Contains("futura", error.ErrorMessage);
        }

        [Fact] // la misma fecha es válida si "hoy" es posterior: la regla depende del reloj, no del calendario real
        public void LaMismaFecha_CambiaDeVeredictoSegunElDiaQueDiceElReloj()
        {
            var fecha = new DateTime(2026, 6, 1);

            Assert.NotEmpty(Validar(Cultivo(fecha), new RelojFijo(new DateTime(2026, 5, 31))));
            Assert.Empty(Validar(Cultivo(fecha), new RelojFijo(new DateTime(2026, 6, 1))));
        }

        [Fact]
        public void SinReloj_UsaElDelSistema_YLaFechaMuyFuturaSigueSiendoInvalida()
        {
            var errores = Validar(Cultivo(DateTime.MaxValue.Date), reloj: null);

            Assert.NotEmpty(errores);
        }

        /// <summary>IServiceProvider mínimo que entrega solo el TimeProvider.</summary>
        private sealed class ServiciosDePrueba : IServiceProvider
        {
            private readonly TimeProvider _reloj;

            public ServiciosDePrueba(TimeProvider reloj) => _reloj = reloj;

            public object GetService(Type serviceType) =>
                serviceType == typeof(TimeProvider) ? _reloj : null;
        }
    }
}
