using System.ComponentModel.DataAnnotations;
using sistema_gestion_cafetera.Core.DTOs.Requests;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>
    /// Valida el formato "Día X: Se aplicó Y" (RN-04) sin levantar la API.
    /// </summary>
    public class RegistrarHistorialRequestTests
    {
        private static bool EsValido(string registro)
        {
            var request = new RegistrarHistorialRequest { Registro = registro };
            var resultados = new List<ValidationResult>();
            return Validator.TryValidateObject(request, new ValidationContext(request), resultados, validateAllProperties: true);
        }

        [Theory]
        [InlineData("Día 15: Se aplicó Urea")]                 // ejemplo exacto de CP-09
        [InlineData("Día 0: Se aplicó Cal dolomita 2 kg")]
        [InlineData("Día 120: Se aplicó Urea")]
        [InlineData("  Día 3: Se aplicó Urea  ")]              // espacios alrededor: el servicio los recorta
        public void FormatoValido_PasaLaValidacion(string registro)
        {
            Assert.True(EsValido(registro));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Se aplicó Urea")]                         // falta "Día X:"
        [InlineData("Día X: Se aplicó Urea")]                  // X no numérico
        [InlineData("Día 15 Se aplicó Urea")]                  // faltan los dos puntos
        [InlineData("Día 15: Aplicó Urea")]                    // falta "Se"
        [InlineData("Día 15: Se aplicó")]                      // falta Y
        [InlineData("Día 15: Se aplicó ")]                     // Y vacío
        [InlineData("Dia 15: Se aplicó Urea")]                 // sin tilde
        [InlineData("día 15: Se aplicó Urea")]                 // minúscula
        [InlineData("Día 15: Se aplicó Urea\nDía 16: Se aplicó Cal")] // varias líneas
        public void FormatoInvalido_FallaLaValidacion(string registro)
        {
            Assert.False(EsValido(registro));
        }

        [Fact]
        public void MensajeDeError_EsElDelContrato()
        {
            var request = new RegistrarHistorialRequest { Registro = "texto libre" };
            var resultados = new List<ValidationResult>();

            Validator.TryValidateObject(request, new ValidationContext(request), resultados, true);

            Assert.Contains(resultados, r => r.ErrorMessage.StartsWith("Formato de registro inválido"));
        }
    }
}
