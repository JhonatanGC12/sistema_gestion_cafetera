using sistema_gestion_cafetera.Core.Common;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>SDGCC-87: vocabulario de EstadoEnvio y reglas de avance de estado.</summary>
    public class EstadosNotificacionTests
    {
        [Theory]
        [InlineData("sent", "Enviado")]
        [InlineData("delivered", "Entregado")]
        [InlineData("read", "Leido")]
        [InlineData("failed", "Fallido")]
        [InlineData("READ", "Leido")]
        public void DesdeProveedor_TraduceLosEstadosDeMeta(string meta, string esperado)
        {
            Assert.Equal(esperado, EstadosNotificacion.DesdeProveedor(meta));
        }

        [Theory]
        [InlineData("deleted")]
        [InlineData("")]
        [InlineData(null)]
        public void DesdeProveedor_EstadoDesconocido_DevuelveNull(string meta)
        {
            Assert.Null(EstadosNotificacion.DesdeProveedor(meta));
        }

        [Theory]
        [InlineData("Pendiente", "Enviado", true)]
        [InlineData("Enviado", "Entregado", true)]
        [InlineData("Entregado", "Leido", true)]
        [InlineData("Enviado", "Leido", true)]        // Meta puede saltarse "delivered"
        [InlineData("Leido", "Entregado", false)]     // aviso tardío: no retrocede
        [InlineData("Entregado", "Enviado", false)]
        [InlineData("Enviado", "Enviado", false)]     // repetido: no cambia nada
        [InlineData("Enviado", "Fallido", true)]
        [InlineData("Entregado", "Fallido", false)]   // ya se entregó: un "failed" tardío no la daña
        [InlineData("Fallido", "Entregado", true)]    // Meta corrige un falso fallo
        [InlineData("Enviado", "Inventado", false)]
        public void PuedeCambiar_SoloAvanza(string actual, string nuevo, bool esperado)
        {
            Assert.Equal(esperado, EstadosNotificacion.PuedeCambiar(actual, nuevo));
        }

        [Fact]
        public void Todos_ContieneLosCincoEstados()
        {
            Assert.Equal(
                new[] { "Pendiente", "Enviado", "Entregado", "Leido", "Fallido" },
                EstadosNotificacion.Todos);
        }
    }
}
