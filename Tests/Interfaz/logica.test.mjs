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
