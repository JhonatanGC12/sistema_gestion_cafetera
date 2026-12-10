/* SDGCC-74 · Lógica pura de la interfaz (sin DOM): formatos, validaciones y mensajes de error.
   Se carga en el navegador como window.GuiaLogica y también se puede probar con Node:
   node --test Tests/Interfaz/logica.test.mjs */
(function (raiz, fabrica) {
  'use strict';
  var logica = fabrica();
  if (typeof module !== 'undefined' && module.exports) module.exports = logica;
  raiz.GuiaLogica = logica;
})(typeof window !== 'undefined' ? window : globalThis, function () {
  'use strict';

  /** "2025-03-16" o "2025-01-15T00:00:00" -> "16/03/2025". Sin usar Date: evita corrimientos por zona horaria. */
  function fechaCorta(texto) {
    var m = /^(\d{4})-(\d{2})-(\d{2})/.exec(texto || '');
    return m ? m[3] + '/' + m[2] + '/' + m[1] : (texto || '');
  }

  /** Fecha local de hoy como "AAAA-MM-DD" (para el máximo del campo de fecha de siembra). */
  function hoyLocal(fecha) {
    var f = fecha || new Date();
    var dos = function (n) { return String(n).padStart(2, '0'); };
    return f.getFullYear() + '-' + dos(f.getMonth() + 1) + '-' + dos(f.getDate());
  }

  /** 7 -> "7 meses", 12 -> "1 año", 18 -> "1 año y 6 meses". */
  function edadLegible(meses) {
    var n = Number(meses);
    if (!Number.isFinite(n) || n < 0) return '';
    if (n < 12) return n + (n === 1 ? ' mes' : ' meses');
    var anios = Math.floor(n / 12);
    var resto = n % 12;
    var a = anios + (anios === 1 ? ' año' : ' años');
    return resto === 0 ? a : a + ' y ' + resto + (resto === 1 ? ' mes' : ' meses');
  }

  /** Quita espacios, guiones, puntos y paréntesis y valida 7 a 15 dígitos con '+' opcional (igual que la API). */
  function normalizarTelefono(texto) {
    var limpio = String(texto || '').replace(/[\s\-.()]/g, '');
    var valido = /^\+?[0-9]{7,15}$/.test(limpio);
    return {
      valido: valido,
      valor: limpio,
      mensaje: valido ? '' : 'El teléfono debe tener entre 7 y 15 dígitos, con el indicativo del país (por ejemplo 573001234567).'
    };
  }

  /** Arma el registro con el formato que exige la API (RN-04): "Día 15: Se aplicó Urea". */
  function componerRegistro(dia, texto) {
    var n = Number(dia);
    var que = String(texto || '').trim();
    if (!Number.isInteger(n) || n < 1) return { valido: false, valor: '', mensaje: 'El día debe ser un número entero desde 1.' };
    if (!que) return { valido: false, valor: '', mensaje: 'Escribe qué se aplicó.' };
    if (/[\r\n]/.test(que)) return { valido: false, valor: '', mensaje: 'Escribe lo que se aplicó en una sola línea.' };
    return { valido: true, valor: 'Día ' + n + ': Se aplicó ' + que, mensaje: '' };
  }

  /** Valida los 3 datos obligatorios del cultivo (RN-01) antes de llamar a la API. */
  function validarCultivo(datos, hoy) {
    var errores = [];
    var tipo = String((datos && datos.tipoCultivo) || '').trim();
    var edad = (datos && datos.edadMeses !== '' && datos.edadMeses !== null && datos.edadMeses !== undefined)
      ? Number(datos.edadMeses) : NaN;
    var fecha = String((datos && datos.fechaSiembra) || '');
    if (!tipo) errores.push('El tipo de cultivo es obligatorio.');
    else if (tipo.length > 100) errores.push('El tipo de cultivo no puede superar los 100 caracteres.');
    if (!Number.isInteger(edad) || edad < 0 || edad > 600) errores.push('La edad debe ser un número entero de meses entre 0 y 600.');
    if (!/^\d{4}-\d{2}-\d{2}$/.test(fecha)) errores.push('La fecha de siembra es obligatoria.');
    else if (fecha > (hoy || hoyLocal())) errores.push('La fecha de siembra no puede ser futura.');
    return {
      valido: errores.length === 0,
      errores: errores,
      valor: { tipoCultivo: tipo, edadMeses: edad, fechaSiembra: fecha }
    };
  }

  /** Líneas de texto para mostrar un error de la API ({ mensaje, errores }) o de conexión. */
  function lineasDeError(estado, cuerpo) {
    var lineas = [];
    if (cuerpo && cuerpo.mensaje) lineas.push(String(cuerpo.mensaje));
    if (cuerpo && cuerpo.errores && typeof cuerpo.errores === 'object') {
      Object.keys(cuerpo.errores).forEach(function (campo) {
        [].concat(cuerpo.errores[campo]).forEach(function (m) { if (m) lineas.push(String(m)); });
      });
    }
    if (lineas.length) return lineas;
    if (estado === 0) return ['No se pudo conectar con el servidor. Revisa tu conexión a internet.'];
    if (estado === 404) return ['No se encontró lo que buscabas.'];
    if (estado >= 500) return ['El servidor tuvo un problema. Intenta de nuevo en un momento.'];
    return ['No se pudo completar la acción (código ' + estado + ').'];
  }

  return {
    fechaCorta: fechaCorta,
    hoyLocal: hoyLocal,
    edadLegible: edadLegible,
    normalizarTelefono: normalizarTelefono,
    componerRegistro: componerRegistro,
    validarCultivo: validarCultivo,
    lineasDeError: lineasDeError
  };
});
