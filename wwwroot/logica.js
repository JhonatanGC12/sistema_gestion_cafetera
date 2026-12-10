/* SDGCC-74 · Lógica pura de la interfaz (sin DOM): formatos, validaciones, fechas del calendario y mensajes de error.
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

  // ------------------------------------------------------------ calendario visual
  // Todo el cálculo de fechas usa UTC y texto "AAAA-MM-DD" para que la zona horaria no mueva ningún día.
  var MESES = ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'septiembre', 'octubre', 'noviembre', 'diciembre'];
  var DIAS = ['domingo', 'lunes', 'martes', 'miércoles', 'jueves', 'viernes', 'sábado'];

  function dos(n) { return String(n).padStart(2, '0'); }

  function nombreMes(indice) { return MESES[indice] || ''; }

  /** "2026-12-17T00:00:00" -> "2026-12-17". Devuelve '' si no empieza con una fecha. */
  function soloFecha(texto) {
    var m = /^(\d{4})-(\d{2})-(\d{2})/.exec(texto || '');
    return m ? m[0] : '';
  }

  function aUtc(texto) {
    var m = /^(\d{4})-(\d{2})-(\d{2})/.exec(texto || '');
    return m ? Date.UTC(Number(m[1]), Number(m[2]) - 1, Number(m[3])) : NaN;
  }

  /** Días enteros desde una fecha hasta otra: diasEntre('2026-12-10', '2026-12-17') = 7. */
  function diasEntre(desde, hasta) {
    var a = aUtc(desde);
    var b = aUtc(hasta);
    return Number.isNaN(a) || Number.isNaN(b) ? NaN : Math.round((b - a) / 86400000);
  }

  /** 0 -> "Hoy", 1 -> "Mañana", 7 -> "En 7 días", -2 -> "Hace 2 días". */
  function textoFaltan(dias) {
    if (!Number.isFinite(dias)) return '';
    if (dias === 0) return 'Hoy';
    if (dias === 1) return 'Mañana';
    if (dias === -1) return 'Ayer';
    return dias > 1 ? 'En ' + dias + ' días' : 'Hace ' + (-dias) + ' días';
  }

  /** "2026-12-17" -> "jueves 17 de diciembre de 2026". */
  function fechaLarga(texto) {
    var t = aUtc(texto);
    if (Number.isNaN(t)) return texto || '';
    var f = new Date(t);
    return DIAS[f.getUTCDay()] + ' ' + f.getUTCDate() + ' de ' + MESES[f.getUTCMonth()] + ' de ' + f.getUTCFullYear();
  }

  /** "2026-12-17" -> { dia: 17, mes: 'dic' } para la etiqueta de cada aplicación. */
  function etiquetaFecha(texto) {
    var m = /^(\d{4})-(\d{2})-(\d{2})/.exec(texto || '');
    return m ? { dia: Number(m[3]), mes: MESES[Number(m[2]) - 1].slice(0, 3) } : { dia: '', mes: '' };
  }

  /** "2026-12-17" -> { anio: 2026, mes: 11 } (mes de 0 a 11), o null. */
  function mesDeFecha(texto) {
    var m = /^(\d{4})-(\d{2})/.exec(texto || '');
    return m ? { anio: Number(m[1]), mes: Number(m[2]) - 1 } : null;
  }

  /** Mueve un { anio, mes } la cantidad de meses indicada (negativa para retroceder). */
  function sumarMes(vista, delta) {
    var total = vista.anio * 12 + vista.mes + delta;
    return { anio: Math.floor(total / 12), mes: ((total % 12) + 12) % 12 };
  }

  /** Filas del calendario de la API -> { 'AAAA-MM-DD': [filas de ese día] }. */
  function agruparPorFecha(filas) {
    var grupos = {};
    (filas || []).forEach(function (fila) {
      var clave = soloFecha(fila && fila.fechaAplicacion);
      if (!clave) return;
      (grupos[clave] = grupos[clave] || []).push(fila);
    });
    return grupos;
  }

  /**
   * Arma la cuadrícula de un mes con la semana empezando en lunes.
   * Devuelve { anio, mes, titulo, semanas }, donde cada semana tiene 7 celdas: null (fuera del mes) o
   * { fecha, dia, esHoy, aplicaciones }.
   */
  function construirMes(anio, mes, porFecha, hoy) {
    var inicio = (new Date(Date.UTC(anio, mes, 1)).getUTCDay() + 6) % 7;
    var diasDelMes = new Date(Date.UTC(anio, mes + 1, 0)).getUTCDate();
    var semanas = [];
    for (var s = 0; s < Math.ceil((inicio + diasDelMes) / 7); s++) {
      var semana = [];
      for (var c = 0; c < 7; c++) {
        var dia = s * 7 + c - inicio + 1;
        if (dia < 1 || dia > diasDelMes) { semana.push(null); continue; }
        var fecha = anio + '-' + dos(mes + 1) + '-' + dos(dia);
        semana.push({
          fecha: fecha,
          dia: dia,
          esHoy: fecha === hoy,
          aplicaciones: porFecha && porFecha[fecha] ? porFecha[fecha].length : 0
        });
      }
      semanas.push(semana);
    }
    return { anio: anio, mes: mes, titulo: MESES[mes] + ' ' + anio, semanas: semanas };
  }

  return {
    fechaCorta: fechaCorta,
    hoyLocal: hoyLocal,
    edadLegible: edadLegible,
    normalizarTelefono: normalizarTelefono,
    componerRegistro: componerRegistro,
    validarCultivo: validarCultivo,
    lineasDeError: lineasDeError,
    nombreMes: nombreMes,
    soloFecha: soloFecha,
    diasEntre: diasEntre,
    textoFaltan: textoFaltan,
    fechaLarga: fechaLarga,
    etiquetaFecha: etiquetaFecha,
    mesDeFecha: mesDeFecha,
    sumarMes: sumarMes,
    agruparPorFecha: agruparPorFecha,
    construirMes: construirMes
  };
});
