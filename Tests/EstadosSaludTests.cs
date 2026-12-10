using sistema_gestion_cafetera.Core.Common;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>SDGCC-59: vocabulario de EstadoSalud.</summary>
    public class EstadosSaludTests
    {
        [Theory]
        [InlineData("Sano", true)]
        [InlineData("sano", true)]
        [InlineData(" SANO ", true)]
        [InlineData("Enfermo", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void EsSano(string estado, bool esperado)
        {
            Assert.Equal(esperado, EstadosSalud.EsSano(estado));
        }

        [Theory]
        [InlineData("Sano", true)]
        [InlineData("enfermo", true)]
        [InlineData("Convaleciente", false)]
        [InlineData(null, false)]
        public void EsValido(string estado, bool esperado)
        {
            Assert.Equal(esperado, EstadosSalud.EsValido(estado));
        }

        [Fact]
        public void ElVocabularioEsCerrado()
        {
            Assert.Equal(new[] { "Sano", "Enfermo" }, EstadosSalud.Todos);
        }
    }
}
