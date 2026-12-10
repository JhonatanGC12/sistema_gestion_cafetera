using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace sistema_gestion_cafetera.Core.Common
{
    /// <summary>
    /// SDGCC-72 · TODA respuesta de error de la API tiene la misma forma:
    ///
    ///   { "mensaje": "texto para mostrar al usuario" }                              (404, 409, 500, ...)
    ///   { "mensaje": "Datos inválidos o faltantes.",
    ///     "errores": { "nombre": [ "El nombre de la finca es obligatoria." ] } }    (400 de validación)
    ///
    /// La interfaz solo necesita leer "mensaje"; "errores" permite marcar cada campo.
    /// </summary>
    public static class RespuestasDeError
    {
        public const string MensajeValidacion = "Datos inválidos o faltantes.";
        public const string MensajeErrorInterno = "Ocurrió un error inesperado. Intente de nuevo más tarde.";

        /// <summary>Convierte el ModelState en { campo: [mensajes] } con nombres en camelCase, como el JSON de la API.</summary>
        public static Dictionary<string, string[]> ErroresPorCampo(ModelStateDictionary estado)
        {
            var errores = new Dictionary<string, string[]>();

            foreach (var entrada in estado)
            {
                if (entrada.Value == null || entrada.Value.Errors.Count == 0) continue;

                var mensajes = entrada.Value.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Valor no válido." : e.ErrorMessage)
                    .Distinct()
                    .ToArray();

                var campo = NombreDeCampo(entrada.Key);
                errores[campo] = errores.TryGetValue(campo, out var previos)
                    ? previos.Concat(mensajes).Distinct().ToArray()
                    : mensajes;
            }

            return errores;
        }

        /// <summary>"TipoCultivo" -> "tipoCultivo"; "$.edadMeses" -> "edadMeses"; "" o "$" (JSON roto) -> "cuerpo".</summary>
        public static string NombreDeCampo(string clave)
        {
            if (string.IsNullOrWhiteSpace(clave)) return "cuerpo";

            var limpio = Regex.Replace(clave, @"^\$\.?", string.Empty);
            if (limpio.Length == 0) return "cuerpo";

            return char.ToLowerInvariant(limpio[0]) + limpio.Substring(1);
        }
    }
}
