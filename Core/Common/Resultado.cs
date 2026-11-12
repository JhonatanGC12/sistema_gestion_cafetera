namespace sistema_gestion_cafetera.Core.Common
{
    public enum TipoError
    {
        Ninguno,
        NoEncontrado, // -> 404
        Validacion,   // -> 400
        Conflicto     // -> 409
    }

    /// <summary>
    /// Resultado de una operación de servicio sin valor de retorno (ej. eliminar).
    /// Los servicios NO conocen HTTP: devuelven esto y el controller lo traduce a un código.
    /// </summary>
    public class Resultado
    {
        public bool Exito { get; init; }
        public TipoError Error { get; init; }
        public string Mensaje { get; init; }

        public static Resultado Ok() => new Resultado { Exito = true };

        public static Resultado Fallo(TipoError error, string mensaje) =>
            new Resultado { Exito = false, Error = error, Mensaje = mensaje };
    }

    /// <summary>Resultado de una operación de servicio que devuelve un valor.</summary>
    public class Resultado<T> : Resultado
    {
        public T Valor { get; init; }

        public static Resultado<T> Ok(T valor) =>
            new Resultado<T> { Exito = true, Valor = valor };

        public new static Resultado<T> Fallo(TipoError error, string mensaje) =>
            new Resultado<T> { Exito = false, Error = error, Mensaje = mensaje };
    }
}
