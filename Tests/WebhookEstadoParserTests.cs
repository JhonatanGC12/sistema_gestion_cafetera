using sistema_gestion_cafetera.Infrastructure.External;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>SDGCC-89: interpretación del cuerpo de POST /notificaciones/webhook-estado (sin BD ni red).</summary>
    public class WebhookEstadoParserTests
    {
        private const string PayloadMeta = @"{
          ""object"": ""whatsapp_business_account"",
          ""entry"": [ { ""id"": ""1"", ""changes"": [ { ""field"": ""messages"", ""value"": {
            ""messaging_product"": ""whatsapp"",
            ""statuses"": [
              { ""id"": ""wamid.AAA"", ""status"": ""delivered"", ""timestamp"": ""1700000000"", ""recipient_id"": ""573001234567"" },
              { ""id"": ""wamid.BBB"", ""status"": ""read"",      ""timestamp"": ""1700000100"" },
              { ""id"": ""wamid.CCC"", ""status"": ""deleted"" },
              { ""id"": ""wamid.DDD"", ""status"": ""failed"", ""errors"": [ { ""code"": 131026, ""title"": ""Message undeliverable"" } ] }
            ] } } ] } ]
        }";

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void SinCuerpo_EsVacio(string cuerpo)
        {
            var analisis = WebhookEstadoParser.Analizar(cuerpo);

            Assert.Equal(FormatoWebhook.Vacio, analisis.Formato);
            Assert.Empty(analisis.Estados);
        }

        [Fact]
        public void JsonRoto_EsInvalido()
        {
            var analisis = WebhookEstadoParser.Analizar("{ no es json");

            Assert.Equal(FormatoWebhook.Invalido, analisis.Formato);
            Assert.False(string.IsNullOrWhiteSpace(analisis.Error));
        }

        [Fact] // TC-NOT-002
        public void FormatoSimple_DeLaMatriz_SeInterpreta()
        {
            var analisis = WebhookEstadoParser.Analizar(@"{""idNotificacion"": ""123"", ""estado"": ""Entregado""}");

            Assert.Equal(FormatoWebhook.Simple, analisis.Formato);
            var aviso = Assert.Single(analisis.Estados);
            Assert.Equal(123, aviso.IdNotificacion);
            Assert.Equal("Entregado", aviso.Estado);
        }

        [Fact]
        public void FormatoSimple_AceptaIdNumerico_YEstadoSinImportarMayusculasNiTilde()
        {
            var analisis = WebhookEstadoParser.Analizar(@"{""idNotificacion"": 7, ""estado"": ""leído""}");

            var aviso = Assert.Single(analisis.Estados);
            Assert.Equal(7, aviso.IdNotificacion);
            Assert.Equal("Leido", aviso.Estado);
        }

        [Theory]
        [InlineData(@"{""idNotificacion"": ""abc"", ""estado"": ""Entregado""}")]
        [InlineData(@"{""idNotificacion"": ""0"", ""estado"": ""Entregado""}")]
        [InlineData(@"{""estado"": ""Entregado""}")]
        [InlineData(@"{""idNotificacion"": ""5""}")]
        [InlineData(@"{""idNotificacion"": ""5"", ""estado"": ""Volando""}")]
        [InlineData(@"{""idNotificacion"": ""5"", ""estado"": """"}")]
        public void FormatoSimple_ConDatosInvalidos_EsInvalido(string cuerpo)
        {
            var analisis = WebhookEstadoParser.Analizar(cuerpo);

            Assert.Equal(FormatoWebhook.Invalido, analisis.Formato);
        }

        [Fact]
        public void PayloadDeMeta_TraduceEstados_YIgnoraLosDesconocidos()
        {
            var analisis = WebhookEstadoParser.Analizar(PayloadMeta);

            Assert.Equal(FormatoWebhook.Meta, analisis.Formato);
            Assert.Equal(3, analisis.Estados.Count); // "deleted" se ignora
            Assert.Equal(("wamid.AAA", "Entregado"), (analisis.Estados[0].IdMensajeProveedor, analisis.Estados[0].Estado));
            Assert.Equal(("wamid.BBB", "Leido"), (analisis.Estados[1].IdMensajeProveedor, analisis.Estados[1].Estado));
            Assert.Equal(("wamid.DDD", "Fallido"), (analisis.Estados[2].IdMensajeProveedor, analisis.Estados[2].Estado));
        }

        [Fact]
        public void PayloadDeMeta_LeeLaFechaUnix_YElMotivoDelFallo()
        {
            var analisis = WebhookEstadoParser.Analizar(PayloadMeta);

            Assert.Equal(
                DateTimeOffset.FromUnixTimeSeconds(1700000000).LocalDateTime,
                analisis.Estados[0].Fecha);
            Assert.Null(analisis.Estados[2].Fecha);
            Assert.Equal("Message undeliverable", analisis.Estados[2].DetalleError);
        }

        [Fact] // Meta también llama al webhook por mensajes entrantes (sin "statuses"): no es error
        public void PayloadDeMeta_SinStatuses_NoGeneraAvisos()
        {
            var analisis = WebhookEstadoParser.Analizar(
                @"{""entry"":[{""changes"":[{""field"":""messages"",""value"":{""messages"":[{""id"":""x""}]}}]}]}");

            Assert.Equal(FormatoWebhook.Meta, analisis.Formato);
            Assert.Empty(analisis.Estados);
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("42")]
        [InlineData(@"{""otra"": 1}")]
        public void CuerpoNoReconocido_EsInvalido(string cuerpo)
        {
            Assert.Equal(FormatoWebhook.Invalido, WebhookEstadoParser.Analizar(cuerpo).Formato);
        }
    }
}
