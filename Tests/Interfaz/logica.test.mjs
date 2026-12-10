// SDGCC-74: pruebas de la lógica pura de la interfaz. Se ejecutan con: node --test Tests/Interfaz/logica.test.mjs
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';

const L = createRequire(import.meta.url)('../../wwwroot/logica.js');

test('fechaCorta convierte a día/mes/año sin corrimiento de zona horaria', () => {
  assert.equal(L.fechaCorta('2025-03-16'), '16/03/2025');
  assert.equal(L.fechaCorta('2025-01-15T00:00:00'), '15/01/2025');
  assert.equal(L.fechaCorta(''), '');
});

test('edadLegible', () => {
  assert.equal(L.edadLegible(0), '0 meses');
  assert.equal(L.edadLegible(1), '1 mes');
  assert.equal(L.edadLegible(7), '7 meses');
  assert.equal(L.edadLegible(12), '1 año');
  assert.equal(L.edadLegible(18), '1 año y 6 meses');
  assert.equal(L.edadLegible(25), '2 años y 1 mes');
  assert.equal(L.edadLegible(-3), '');
});

test('normalizarTelefono acepta lo que acepta la API y limpia separadores', () => {
  assert.deepEqual(L.normalizarTelefono('+57 300 123-4567'), { valido: true, valor: '+573001234567', mensaje: '' });
  assert.equal(L.normalizarTelefono('573001234567').valido, true);
  assert.equal(L.normalizarTelefono('123456').valido, false);      // menos de 7 dígitos
  assert.equal(L.normalizarTelefono('1234567890123456').valido, false); // más de 15
  assert.equal(L.normalizarTelefono('abc1234567').valido, false);
  assert.equal(L.normalizarTelefono('').valido, false);
});

test('componerRegistro produce el formato exigido por la API (RN-04)', () => {
  const ok = L.componerRegistro('15', ' Urea ');
  assert.equal(ok.valido, true);
  assert.equal(ok.valor, 'Día 15: Se aplicó Urea');
  assert.match(ok.valor, /^\s*Día [0-9]+: Se aplicó \S.*$/);
  assert.equal(L.componerRegistro('0', 'Urea').valido, false);
  assert.equal(L.componerRegistro('1.5', 'Urea').valido, false);
  assert.equal(L.componerRegistro('3', '   ').valido, false);
  assert.equal(L.componerRegistro('3', 'Urea\nOtra').valido, false);
});

test('validarCultivo aplica las reglas de RN-01', () => {
  const hoy = '2026-12-09';
  const bueno = L.validarCultivo({ tipoCultivo: ' Castillo ', edadMeses: '7', fechaSiembra: '2026-05-01' }, hoy);
  assert.equal(bueno.valido, true);
  assert.deepEqual(bueno.valor, { tipoCultivo: 'Castillo', edadMeses: 7, fechaSiembra: '2026-05-01' });

  assert.equal(L.validarCultivo({ tipoCultivo: '', edadMeses: '7', fechaSiembra: '2026-05-01' }, hoy).valido, false);
  assert.equal(L.validarCultivo({ tipoCultivo: 'X', edadMeses: '', fechaSiembra: '2026-05-01' }, hoy).valido, false);
  assert.equal(L.validarCultivo({ tipoCultivo: 'X', edadMeses: '601', fechaSiembra: '2026-05-01' }, hoy).valido, false);
  assert.equal(L.validarCultivo({ tipoCultivo: 'X', edadMeses: '-1', fechaSiembra: '2026-05-01' }, hoy).valido, false);
  assert.equal(L.validarCultivo({ tipoCultivo: 'X', edadMeses: '1.5', fechaSiembra: '2026-05-01' }, hoy).valido, false);
  assert.equal(L.validarCultivo({ tipoCultivo: 'X', edadMeses: '3', fechaSiembra: '' }, hoy).valido, false);
  const futura = L.validarCultivo({ tipoCultivo: 'X', edadMeses: '3', fechaSiembra: '2026-12-10' }, hoy);
  assert.equal(futura.valido, false);
  assert.match(futura.errores[0], /futura/);
  assert.equal(L.validarCultivo({ tipoCultivo: 'X', edadMeses: '3', fechaSiembra: '2026-12-09' }, hoy).valido, true); // hoy sí
  assert.equal(L.validarCultivo({ tipoCultivo: 'x'.repeat(101), edadMeses: '3', fechaSiembra: '2026-05-01' }, hoy).valido, false);
});

test('lineasDeError usa el mensaje de la API y cae a textos claros', () => {
  assert.deepEqual(L.lineasDeError(400, { mensaje: 'Datos inválidos', errores: { Nombre: ['Obligatorio'], Ubicacion: 'Muy larga' } }),
    ['Datos inválidos', 'Obligatorio', 'Muy larga']);
  assert.match(L.lineasDeError(0, null)[0], /conexión/);
  assert.match(L.lineasDeError(404, null)[0], /No se encontró/);
  assert.match(L.lineasDeError(500, null)[0], /servidor/);
  assert.match(L.lineasDeError(418, null)[0], /418/);
});

test('hoyLocal da AAAA-MM-DD con ceros', () => {
  assert.equal(L.hoyLocal(new Date(2026, 0, 5)), '2026-01-05');
});

// ---- Calendario visual (mejora de la interfaz)

test('diasEntre y textoFaltan cuentan días enteros sin depender de la zona horaria', () => {
  assert.equal(L.diasEntre('2026-12-10', '2026-12-17'), 7);
  assert.equal(L.diasEntre('2026-12-10', '2026-12-10'), 0);
  assert.equal(L.diasEntre('2026-12-10', '2026-12-08'), -2);
  assert.equal(L.diasEntre('2026-12-30', '2027-01-02'), 3); // cruza de año
  assert.equal(L.diasEntre('2026-12-10T00:00:00', '2026-12-11'), 1);
  assert.ok(Number.isNaN(L.diasEntre('', '2026-12-11')));
  assert.equal(L.textoFaltan(0), 'Hoy');
  assert.equal(L.textoFaltan(1), 'Mañana');
  assert.equal(L.textoFaltan(7), 'En 7 días');
  assert.equal(L.textoFaltan(-1), 'Ayer');
  assert.equal(L.textoFaltan(-3), 'Hace 3 días');
  assert.equal(L.textoFaltan(NaN), '');
});

test('fechaLarga y etiquetaFecha', () => {
  assert.equal(L.fechaLarga('2026-12-17'), 'jueves 17 de diciembre de 2026');
  assert.equal(L.fechaLarga('2027-01-30T00:00:00'), 'sábado 30 de enero de 2027');
  assert.equal(L.fechaLarga('nada'), 'nada');
  assert.deepEqual(L.etiquetaFecha('2026-12-17'), { dia: 17, mes: 'dic' });
  assert.deepEqual(L.etiquetaFecha('2027-05-30T00:00:00'), { dia: 30, mes: 'may' });
});

test('mesDeFecha y sumarMes cruzan los años en los dos sentidos', () => {
  assert.deepEqual(L.mesDeFecha('2026-12-17'), { anio: 2026, mes: 11 });
  assert.equal(L.mesDeFecha(''), null);
  assert.deepEqual(L.sumarMes({ anio: 2026, mes: 11 }, 1), { anio: 2027, mes: 0 });
  assert.deepEqual(L.sumarMes({ anio: 2027, mes: 0 }, -1), { anio: 2026, mes: 11 });
  assert.deepEqual(L.sumarMes({ anio: 2026, mes: 5 }, -18), { anio: 2024, mes: 11 });
});

test('agruparPorFecha junta las aplicaciones de un mismo día', () => {
  const grupos = L.agruparPorFecha([
    { fechaAplicacion: '2027-09-27T00:00:00', insumo: 'Mezcla' },
    { fechaAplicacion: '2027-09-27', insumo: 'Óxido de magnesio' },
    { fechaAplicacion: '2027-05-30', insumo: 'Urea' },
    { insumo: 'sin fecha' }
  ]);
  assert.deepEqual(Object.keys(grupos).sort(), ['2027-05-30', '2027-09-27']);
  assert.equal(grupos['2027-09-27'].length, 2);
  assert.deepEqual(L.agruparPorFecha(null), {});
});

test('construirMes: semana desde el lunes, días del mes y marcas de hoy y de aplicaciones', () => {
  // Diciembre de 2026 empieza en martes y tiene 31 días.
  const grupos = L.agruparPorFecha([{ fechaAplicacion: '2026-12-17' }, { fechaAplicacion: '2026-12-17' }]);
  const mes = L.construirMes(2026, 11, grupos, '2026-12-10');
  assert.equal(mes.titulo, 'diciembre 2026');
  assert.equal(mes.semanas.length, 5);
  assert.ok(mes.semanas.every((s) => s.length === 7));
  assert.equal(mes.semanas[0][0], null);            // lunes 30 de noviembre: fuera del mes
  assert.equal(mes.semanas[0][1].fecha, '2026-12-01'); // martes
  const celdas = mes.semanas.flat().filter(Boolean);
  assert.equal(celdas.length, 31);
  assert.equal(celdas.filter((c) => c.esHoy).map((c) => c.fecha).join(), '2026-12-10');
  assert.equal(celdas.find((c) => c.fecha === '2026-12-17').aplicaciones, 2);
  assert.equal(celdas.find((c) => c.fecha === '2026-12-18').aplicaciones, 0);
  // Febrero de 2027 empieza en lunes y tiene 28 días: exactamente 4 semanas completas.
  const febrero = L.construirMes(2027, 1, {}, '2026-12-10');
  assert.equal(febrero.semanas.length, 4);
  assert.equal(febrero.semanas[0][0].fecha, '2027-02-01');
  assert.equal(febrero.semanas.flat().filter(Boolean).length, 28);
  // Febrero bisiesto de 2028 tiene 29 días.
  assert.equal(L.construirMes(2028, 1, {}, '').semanas.flat().filter(Boolean).length, 29);
});
