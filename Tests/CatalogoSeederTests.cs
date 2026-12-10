using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Infrastructure.Seed;
using Xunit;

namespace sistema_gestion_cafetera.Tests
{
    /// <summary>SDGCC-58: carga inicial de insumos y reglas (todo o nada, idempotente).</summary>
    public class CatalogoSeederTests : IDisposable
    {
        private const string CatalogoValido = @"{
          ""insumos"": [ { ""nombre"": ""Fertilizante X"", ""unidadMedida"": ""kg"" }, { ""nombre"": ""Líquido Y"", ""unidadMedida"": ""L"" } ],
          ""reglas"": [
            { ""tipoCultivo"": ""Castillo"", ""insumo"": ""Fertilizante X"", ""diasDesdeSiembra"": 60, ""intervaloDias"": 180, ""repeticiones"": 4, ""cantidadAplicar"": 0.5 },
            { ""tipoCultivo"": ""Castillo"", ""insumo"": ""Líquido Y"", ""diasDesdeSiembra"": 30, ""cantidadAplicar"": 1, ""edadMinimaMeses"": 0, ""edadMaximaMeses"": 12 }
          ]
        }";

        private readonly BaseDeDatosDePrueba _bd = new BaseDeDatosDePrueba();

        public void Dispose() => _bd.Dispose();

        private async Task<ResultadoCatalogo> Cargar(string json)
        {
            using var db = _bd.CrearContexto();
            return await CatalogoSeeder.CargarAsync(db, json);
        }

        [Fact]
        public async Task CargaInsumosYReglas()
        {
            var r = await Cargar(CatalogoValido);

            Assert.True(r.Exito, string.Join(" | ", r.Errores));
            Assert.Equal(2, r.InsumosCreados);
            Assert.Equal(2, r.ReglasCreadas);

            using var db = _bd.CrearContexto();
            Assert.Equal("kg", db.Insumos.Single(i => i.NombreDescripcion == "Fertilizante X").UnidadMedida);
            var regla = db.ReglasFertilizacion.Single(x => x.DiasDesdeSiembra == 30);
            Assert.Equal(12, regla.EdadMaximaMeses);
            Assert.Equal(1, regla.Repeticiones); // valor por defecto cuando el JSON no lo indica
        }

        [Fact]
        public async Task EsIdempotente_CargarDosVecesNoDuplica()
        {
            await Cargar(CatalogoValido);

            var segunda = await Cargar(CatalogoValido);

            Assert.True(segunda.Exito);
            Assert.Equal(0, segunda.InsumosCreados);
            Assert.Equal(0, segunda.ReglasCreadas);
            Assert.Equal(2, segunda.ReglasOmitidas);
            using var db = _bd.CrearContexto();
            Assert.Equal(2, db.Insumos.Count());
            Assert.Equal(2, db.ReglasFertilizacion.Count());
        }

        [Fact]
        public async Task SiCambiaLaUnidad_ActualizaElInsumoExistente()
        {
            await Cargar(CatalogoValido);

            var r = await Cargar(CatalogoValido.Replace(@"""nombre"": ""Fertilizante X"", ""unidadMedida"": ""kg""",
                                                       @"""nombre"": ""fertilizante x"", ""unidadMedida"": ""g"""));

            Assert.True(r.Exito, string.Join(" | ", r.Errores));
            Assert.Equal(1, r.InsumosActualizados);
            using var db = _bd.CrearContexto();
            Assert.Equal("g", db.Insumos.Single(i => i.NombreDescripcion == "Fertilizante X").UnidadMedida);
        }

        [Theory]
        [InlineData(@"{ ""insumos"": [ { ""nombre"": """", ""unidadMedida"": ""kg"" } ] }", "nombre")]
        [InlineData(@"{ ""insumos"": [ { ""nombre"": ""A"", ""unidadMedida"": ""toneladas"" } ] }", "unidadMedida")]
        [InlineData(@"{ ""insumos"": [ { ""nombre"": ""A"", ""unidadMedida"": ""kg"" }, { ""nombre"": ""a"", ""unidadMedida"": ""kg"" } ] }", "repetido")]
        [InlineData(@"{ ""reglas"": [ { ""tipoCultivo"": ""Castillo"", ""insumo"": ""Fantasma"", ""diasDesdeSiembra"": 1, ""cantidadAplicar"": 1 } ] }", "no está definido")]
        [InlineData(@"{ ""insumos"": [ { ""nombre"": ""A"", ""unidadMedida"": ""kg"" } ], ""reglas"": [ { ""tipoCultivo"": ""Castillo"", ""insumo"": ""A"", ""diasDesdeSiembra"": -5, ""cantidadAplicar"": 1 } ] }", "negativo")]
        [InlineData(@"{ ""insumos"": [ { ""nombre"": ""A"", ""unidadMedida"": ""kg"" } ], ""reglas"": [ { ""tipoCultivo"": ""Castillo"", ""insumo"": ""A"", ""diasDesdeSiembra"": 1, ""repeticiones"": 3, ""cantidadAplicar"": 1 } ] }", "IntervaloDias")]
        [InlineData("{ esto no es json", "JSON")]
        public async Task CatalogoInvalido_NoGuardaNada_YExplicaElMotivo(string json, string fragmentoDelError)
        {
            var r = await Cargar(json);

            Assert.False(r.Exito);
            Assert.Contains(r.Errores, e => e.Contains(fragmentoDelError));
            using var db = _bd.CrearContexto();
            Assert.Empty(db.Insumos);
            Assert.Empty(db.ReglasFertilizacion);
        }

        [Fact] // todo o nada: una regla mala impide guardar también los insumos buenos
        public async Task UnaFilaMala_ImpideGuardarLasBuenas()
        {
            var json = @"{ ""insumos"": [ { ""nombre"": ""Bueno"", ""unidadMedida"": ""kg"" } ],
                          ""reglas"": [ { ""tipoCultivo"": """", ""insumo"": ""Bueno"", ""diasDesdeSiembra"": 1, ""cantidadAplicar"": 1 } ] }";

            var r = await Cargar(json);

            Assert.False(r.Exito);
            using var db = _bd.CrearContexto();
            Assert.Empty(db.Insumos);
        }

        [Fact] // el archivo que viaja en el repositorio debe ser siempre cargable
        public async Task ElCatalogoDelRepositorio_EsValido()
        {
            var ruta = Path.Combine(HistorialApiFactory.BuscarRaizDelProyecto(), "Infrastructure", "Seed", "CatalogoFertilizacion.json");

            var r = await Cargar(await File.ReadAllTextAsync(ruta));

            Assert.True(r.Exito, string.Join(" | ", r.Errores));
            Assert.True(r.InsumosCreados > 0);
            Assert.True(r.ReglasCreadas > 0);
        }
    }
}
