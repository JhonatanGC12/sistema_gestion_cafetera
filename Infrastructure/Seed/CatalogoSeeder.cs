using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using sistema_gestion_cafetera.Application.Calendario;
using sistema_gestion_cafetera.Core.Common;
using sistema_gestion_cafetera.Core.Entities;
using sistema_gestion_cafetera.Infrastructure.Data;

namespace sistema_gestion_cafetera.Infrastructure.Seed
{
    public class ResultadoCatalogo
    {
        public int InsumosCreados { get; set; }
        public int InsumosActualizados { get; set; }
        public int ReglasCreadas { get; set; }
        public int ReglasOmitidas { get; set; }
        public List<string> Errores { get; } = new List<string>();

        public bool Exito => Errores.Count == 0;
    }

    /// <summary>
    /// SDGCC-58 · Carga inicial de insumos y reglas desde un JSON que mantiene Datos.
    /// Todo o nada: si una sola fila es inválida no se guarda nada y se devuelve la lista de errores.
    /// Es idempotente: ejecutarlo dos veces no duplica filas.
    /// </summary>
    public static class CatalogoSeeder
    {
        private static readonly JsonSerializerOptions Opciones = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        private class CatalogoDto
        {
            public List<InsumoDto> Insumos { get; set; } = new List<InsumoDto>();
            public List<ReglaDto> Reglas { get; set; } = new List<ReglaDto>();
        }

        private class InsumoDto
        {
            public string Nombre { get; set; }
            public string UnidadMedida { get; set; }
        }

        private class ReglaDto
        {
            public string TipoCultivo { get; set; }
            public string Insumo { get; set; }
            public int DiasDesdeSiembra { get; set; }
            public int IntervaloDias { get; set; }
            public int Repeticiones { get; set; } = 1;
            public float CantidadAplicar { get; set; }
            public int EdadMinimaMeses { get; set; }
            public int? EdadMaximaMeses { get; set; }
        }

        public static async Task<ResultadoCatalogo> CargarAsync(AppDbContext db, string json)
        {
            var resultado = new ResultadoCatalogo();

            CatalogoDto catalogo;
            try
            {
                catalogo = JsonSerializer.Deserialize<CatalogoDto>(json ?? string.Empty, Opciones);
            }
            catch (JsonException ex)
            {
                resultado.Errores.Add($"El catálogo no es un JSON válido: {ex.Message}");
                return resultado;
            }

            if (catalogo == null)
            {
                resultado.Errores.Add("El catálogo está vacío.");
                return resultado;
            }

            // ---------- 1) Validar TODO antes de tocar la BD ----------
            var nombresEnArchivo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < catalogo.Insumos.Count; i++)
            {
                var insumo = catalogo.Insumos[i];
                var etiqueta = $"insumos[{i}]";

                if (string.IsNullOrWhiteSpace(insumo.Nombre))
                    resultado.Errores.Add($"{etiqueta}: el nombre es obligatorio.");
                else if (!nombresEnArchivo.Add(insumo.Nombre.Trim()))
                    resultado.Errores.Add($"{etiqueta}: el insumo '{insumo.Nombre}' está repetido en el archivo.");

                if (!UnidadesMedida.EsValida(insumo.UnidadMedida))
                    resultado.Errores.Add(
                        $"{etiqueta}: unidadMedida '{insumo.UnidadMedida}' no es válida. Permitidas: {string.Join(", ", UnidadesMedida.Todas)}.");
            }

            var insumosEnBd = (await db.Insumos.ToListAsync())
                .Where(i => !string.IsNullOrWhiteSpace(i.NombreDescripcion))
                .GroupBy(i => i.NombreDescripcion.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < catalogo.Reglas.Count; i++)
            {
                var regla = catalogo.Reglas[i];
                var etiqueta = $"reglas[{i}]";

                var existe = !string.IsNullOrWhiteSpace(regla.Insumo)
                    && (nombresEnArchivo.Contains(regla.Insumo.Trim()) || insumosEnBd.ContainsKey(regla.Insumo.Trim()));
                if (!existe)
                    resultado.Errores.Add($"{etiqueta}: el insumo '{regla.Insumo}' no está definido.");

                var motivo = ReglaFertilizacionValidador.Validar(new ReglaFertilizacion
                {
                    TipoCultivo = regla.TipoCultivo,
                    DiasDesdeSiembra = regla.DiasDesdeSiembra,
                    IntervaloDias = regla.IntervaloDias,
                    Repeticiones = regla.Repeticiones,
                    CantidadAplicar = regla.CantidadAplicar,
                    EdadMinimaMeses = regla.EdadMinimaMeses,
                    EdadMaximaMeses = regla.EdadMaximaMeses
                });
                if (motivo != null)
                    resultado.Errores.Add($"{etiqueta}: {motivo}");
            }

            if (!resultado.Exito)
                return resultado;

            // ---------- 2) Aplicar en una sola transacción ----------
            await using var transaccion = await db.Database.BeginTransactionAsync();

            foreach (var dto in catalogo.Insumos)
            {
                var nombre = dto.Nombre.Trim();
                var unidad = dto.UnidadMedida.Trim();

                if (insumosEnBd.TryGetValue(nombre, out var existente))
                {
                    if (existente.UnidadMedida != unidad)
                    {
                        existente.UnidadMedida = unidad;
                        resultado.InsumosActualizados++;
                    }
                }
                else
                {
                    var nuevo = new Insumo { NombreDescripcion = nombre, UnidadMedida = unidad };
                    db.Insumos.Add(nuevo);
                    insumosEnBd[nombre] = nuevo;
                    resultado.InsumosCreados++;
                }
            }

            await db.SaveChangesAsync(); // asigna los IdInsumo nuevos

            var reglasEnBd = await db.ReglasFertilizacion.ToListAsync();

            foreach (var dto in catalogo.Reglas)
            {
                var insumo = insumosEnBd[dto.Insumo.Trim()];
                var tipo = dto.TipoCultivo.Trim();

                var yaExiste = reglasEnBd.Any(r =>
                    string.Equals(r.TipoCultivo, tipo, StringComparison.OrdinalIgnoreCase)
                    && r.IdInsumo == insumo.IdInsumo
                    && r.DiasDesdeSiembra == dto.DiasDesdeSiembra
                    && r.IntervaloDias == dto.IntervaloDias
                    && r.Repeticiones == dto.Repeticiones
                    && r.EdadMinimaMeses == dto.EdadMinimaMeses
                    && r.EdadMaximaMeses == dto.EdadMaximaMeses);

                if (yaExiste)
                {
                    resultado.ReglasOmitidas++;
                    continue;
                }

                var nueva = new ReglaFertilizacion
                {
                    TipoCultivo = tipo,
                    IdInsumo = insumo.IdInsumo,
                    DiasDesdeSiembra = dto.DiasDesdeSiembra,
                    IntervaloDias = dto.IntervaloDias,
                    Repeticiones = dto.Repeticiones,
                    CantidadAplicar = dto.CantidadAplicar,
                    EdadMinimaMeses = dto.EdadMinimaMeses,
                    EdadMaximaMeses = dto.EdadMaximaMeses
                };
                db.ReglasFertilizacion.Add(nueva);
                reglasEnBd.Add(nueva);
                resultado.ReglasCreadas++;
            }

            await db.SaveChangesAsync();
            await transaccion.CommitAsync();

            return resultado;
        }
    }
}
