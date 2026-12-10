using Microsoft.AspNetCore.Mvc;
using sistema_gestion_cafetera.Application.Services;
using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.DTOs.Responses;
using sistema_gestion_cafetera.Infrastructure.Data;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>SDGCC-57: la cantidad del calendario se entrega como texto con su unidad.</summary>
    public class UnidadMedidaTests : IDisposable
    {
        private readonly BaseDeDatosDePrueba _bd = new BaseDeDatosDePrueba();

        public void Dispose() => _bd.Dispose();

        [Theory]
        [InlineData(2.5f, "kg", "2.5 kg")]
        [InlineData(1f, "L", "1 L")]
        [InlineData(0.25f, "bulto", "0.25 bulto")]
        [InlineData(2.5f, null, "2.5")]
        [InlineData(2.5f, "", "2.5")]
        [InlineData(2.5f, "  kg ", "2.5 kg")]
        public void FormatearCantidad_AgregaLaUnidadSiExiste(float cantidad, string unidad, string esperado)
        {
            Assert.Equal(esperado, UnidadesMedida.FormatearCantidad(cantidad, unidad));
        }

        [Fact] // siempre punto decimal, sin importar la cultura del servidor
        public void FormatearCantidad_UsaPuntoDecimal_AunConCulturaEspanola()
        {
            var anterior = System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("es-CO");
                Assert.Equal("2.5 kg", UnidadesMedida.FormatearCantidad(2.5f, "kg"));
            }
            finally
            {
                System.Globalization.CultureInfo.CurrentCulture = anterior;
            }
        }

        [Theory]
        [InlineData("kg", true)]
        [InlineData("mL", true)]
        [InlineData("toneladas", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void EsValida_SoloAceptaLasUnidadesDelVocabulario(string unidad, bool esperado)
        {
            Assert.Equal(esperado, UnidadesMedida.EsValida(unidad));
        }

        [Fact] // CA-02 / contrato: {"fechaAplicacion","insumo","cantidad"} con cantidad = "2.5 kg"
        public async Task Calendario_DevuelveLaCantidadConSuUnidad()
        {
            var idEvento = _bd.CrearEvento(new DateTime(2026, 11, 15), insumo: "Urea", cantidad: 2.5f, unidadMedida: "kg");
            int idCultivo;
            using (var db = _bd.CrearContexto())
                idCultivo = db.EventosCalendario.Find(idEvento).IdCultivo;

            using var contexto = _bd.CrearContexto();
            var servicio = new CalendarioService(new CultivoRepository(contexto), new CalendarioHistorialRepository(contexto));
            var resultado = await servicio.ObtenerAsync(idCultivo);

            Assert.True(resultado.Exito);
            Assert.Equal("2.5 kg", Assert.Single(resultado.Valor.Calendario).Cantidad);
        }
    }
}
