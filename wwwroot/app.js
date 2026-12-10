/* Interfaz web de la Guía Cafetera (SDGCC-74 y mejora visual).
   JavaScript sin dependencias ni paso de compilación; la sirve la propia API desde wwwroot.
   Pantallas: inicio, fincas (con teléfono de contacto), cultivos de una finca, y por cultivo su calendario
   (vista de mes + próximas aplicaciones) e historial.
   Contrato de la API: docs/GUIA_CONSUMO_API.md. */
(function () {
  'use strict';

  var L = window.GuiaLogica;
  var API = '/api/v1';
  var TIPOS_SUGERIDOS = ['Castillo', 'Caturra'];
  var app = document.getElementById('app');
  var estado = { usuario: null };

  // PERSONALIZAR: los textos principales de la pantalla de inicio están aquí, en un solo lugar.
  var TEXTOS = {
    titulo: 'Tu cafetal, siempre al día',
    subtitulo: 'Registra tu cultivo y recibe por WhatsApp un aviso antes de cada fertilización. Sin papeles y sin olvidos.',
    botonNuevo: 'Comenzar',
    botonConFincas: 'Entrar a mis fincas',
    pasos: [
      ['Anota tu teléfono', 'Es el WhatsApp donde llegarán tus avisos.'],
      ['Registra tu finca y cultivo', 'Solo pedimos tipo de cultivo, edad y fecha de siembra.'],
      ['Sigue tu calendario', 'Te avisamos una semana antes y el mismo día de cada aplicación.']
    ]
  };

  // PERSONALIZAR: cuánto dura cada mensaje emergente en pantalla (milisegundos).
  var DURACION_EXITO = 5000;
  var DURACION_ERROR = 9000;

  // ---------------------------------------------------------------- utilidades de DOM
  function h(etiqueta, atributos) {
    var el = document.createElement(etiqueta);
    Object.keys(atributos || {}).forEach(function (k) {
      var v = atributos[k];
      if (v === null || v === undefined || v === false) return;
      if (k.indexOf('on') === 0) el.addEventListener(k.slice(2), v);
      else if (k === 'class') el.className = v;
      else if (v === true) el.setAttribute(k, '');
      else el.setAttribute(k, v);
    });
    var hijos = Array.prototype.slice.call(arguments, 2);
    hijos.forEach(function agregar(hijo) {
      if (hijo === null || hijo === undefined || hijo === false) return;
      if (Array.isArray(hijo)) return hijo.forEach(agregar);
      el.append(hijo.nodeType ? hijo : document.createTextNode(String(hijo)));
    });
    return el;
  }

  /** Dibuja un SVG que está escrito aquí mismo (nunca datos del usuario), sin usar innerHTML. */
  function svg(texto) {
    var doc = new DOMParser().parseFromString(texto, 'image/svg+xml');
    return document.importNode(doc.documentElement, true);
  }

  function campo(id, etiqueta, atributosInput, ayuda) {
    var entrada = h('input', Object.assign({ id: id, name: id }, atributosInput));
    return h('div', { class: 'campo' },
      h('label', { for: id }, etiqueta),
      entrada,
      ayuda ? h('span', { class: 'ayuda', id: id + '-ayuda' }, ayuda) : null);
  }

  // ---------------------------------------------------------------- mensajes y red
  /** Mensaje emergente. Éxito por defecto; tipo 'error' para los avisos rojos. Se pausa al pasar el cursor. */
  function avisar(lineas, tipo) {
    var cuerpo = [].concat(lineas);
    var esError = tipo === 'error';
    var duracion = esError ? DURACION_ERROR : DURACION_EXITO;
    var caja = document.getElementById('mensajes');
    var cerrar = h('button', { class: 'mensaje-cerrar', type: 'button', 'aria-label': 'Cerrar mensaje' }, '×');
    var barra = h('span', { class: 'mensaje-barra', 'aria-hidden': 'true' });
    barra.style.setProperty('--duracion', duracion + 'ms');
    var mensaje = h('div', { class: 'mensaje' + (esError ? ' mensaje-error' : ''), role: esError ? 'alert' : 'status' },
      h('span', { class: 'mensaje-icono', 'aria-hidden': 'true' }, esError ? '!' : '✓'),
      h('div', { class: 'mensaje-texto' },
        h('p', {}, cuerpo[0]),
        cuerpo.length > 1 ? h('ul', {}, cuerpo.slice(1).map(function (l) { return h('li', {}, l); })) : null),
      cerrar, barra);

    var restante = duracion;
    var desde = 0;
    var temporizador = null;
    var cerrado = false;
    function quitar() {
      if (cerrado) return;
      cerrado = true;
      clearTimeout(temporizador);
      mensaje.classList.add('saliendo');
      setTimeout(function () { mensaje.remove(); }, 300);
    }
    function arrancar() {
      desde = Date.now();
      barra.style.animationPlayState = 'running';
      temporizador = setTimeout(quitar, restante);
    }
    function pausar() {
      clearTimeout(temporizador);
      restante -= Date.now() - desde;
      barra.style.animationPlayState = 'paused';
    }
    cerrar.addEventListener('click', quitar);
    mensaje.addEventListener('mouseenter', pausar);
    mensaje.addEventListener('mouseleave', arrancar);

    while (caja.children.length >= 4) caja.firstElementChild.remove(); // nunca más de 4 a la vez
    caja.append(mensaje);
    arrancar();
  }

  /** Ventana de confirmación bonita en lugar de window.confirm. Devuelve una promesa con true o false. */
  function confirmar(opciones) {
    return new Promise(function (resolver) {
      if (typeof HTMLDialogElement === 'undefined') return resolver(window.confirm(opciones.texto));
      var aceptar = h('button', { class: 'boton ' + (opciones.peligro ? 'boton-peligro-solido' : ''), type: 'button' }, opciones.boton || 'Aceptar');
      var cancelar = h('button', { class: 'boton boton-secundario', type: 'button' }, 'Cancelar');
      var dialogo = h('dialog', { class: 'dialogo', 'aria-labelledby': 'dialogo-titulo' },
        h('div', { class: 'dialogo-caja' },
          h('h2', { id: 'dialogo-titulo' }, opciones.titulo),
          h('p', {}, opciones.texto),
          h('div', { class: 'acciones' }, cancelar, aceptar)));
      aceptar.addEventListener('click', function () { dialogo.close('si'); });
      cancelar.addEventListener('click', function () { dialogo.close('no'); });
      dialogo.addEventListener('click', function (e) { if (e.target === dialogo) dialogo.close('no'); });
      dialogo.addEventListener('close', function () {
        var acepto = dialogo.returnValue === 'si';
        dialogo.remove();
        resolver(acepto);
      });
      document.body.append(dialogo);
      dialogo.showModal();
      cancelar.focus();
    });
  }

  function avisarError(error) {
    avisar(error && error.lineas ? error.lineas : ['Ocurrió un error inesperado.'], 'error');
  }

  function enLinea() { return navigator.onLine !== false; }

  // RNF-02: sin red no se registra ni se cambia nada. Los controles que escriben llevan data-escribe.
  function aplicarEstadoRed() {
    var sinRed = !enLinea();
    document.getElementById('aviso-red').hidden = !sinRed;
    document.querySelectorAll('[data-escribe]').forEach(function (el) {
      el.disabled = sinRed || el.dataset.ocupado === '1';
    });
  }
  window.addEventListener('online', aplicarEstadoRed);
  window.addEventListener('offline', aplicarEstadoRed);

  function ocupado(boton, valor) {
    if (!boton) return;
    boton.dataset.ocupado = valor ? '1' : '0';
    aplicarEstadoRed();
  }

  // ---------------------------------------------------------------- acceso a la API
  function ErrorApi(estadoHttp, cuerpo) {
    this.estado = estadoHttp;
    this.lineas = L.lineasDeError(estadoHttp, cuerpo);
  }

  function api(metodo, ruta, cuerpo) {
    var opciones = { method: metodo, headers: { Accept: 'application/json' } };
    if (cuerpo !== undefined) {
      opciones.headers['Content-Type'] = 'application/json';
      opciones.body = JSON.stringify(cuerpo);
    }
    return fetch(API + ruta, opciones).catch(function () {
      throw new ErrorApi(0, null);
    }).then(function (respuesta) {
      if (respuesta.status === 204) return null;
      return respuesta.text().then(function (texto) {
        var datos = null;
        if (texto) { try { datos = JSON.parse(texto); } catch (e) { datos = null; } }
        if (!respuesta.ok) throw new ErrorApi(respuesta.status, datos);
        return datos;
      });
    });
  }

  /** Ejecuta una acción de escritura: bloquea sin red, deshabilita el botón y muestra el resultado. */
  function escribir(boton, accion, mensajeExito) {
    if (!enLinea()) {
      avisar(['Sin conexión: espera a que vuelva la red para guardar.'], 'error');
      return Promise.resolve(false);
    }
    ocupado(boton, true);
    return accion().then(function () {
      if (mensajeExito) avisar(mensajeExito);
      return true;
    }).catch(function (error) {
      avisarError(error);
      return false;
    }).then(function (ok) {
      ocupado(boton, false);
      return ok;
    });
  }

  function cargarUsuario() {
    return api('GET', '/usuarios').then(function (lista) {
      estado.usuario = lista && lista.length ? lista[0] : null;
    });
  }

  // ---------------------------------------------------------------- pantalla: inicio
  var ARTE_TAZA = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 260 220" role="img" aria-label="Taza de café humeante con granos">' +
    '<ellipse cx="124" cy="196" rx="96" ry="12" class="plato"/>' +
    '<path class="vapor v1" d="M92 72c-12-14 12-22 0-38"/>' +
    '<path class="vapor v2" d="M120 74c-12-16 12-24 0-42"/>' +
    '<path class="vapor v3" d="M148 72c-12-14 12-22 0-38"/>' +
    '<path class="asa" d="M170 108h14a24 24 0 0 1 0 48h-18" fill="none" stroke-width="12" stroke-linecap="round"/>' +
    '<path class="taza" d="M64 92h116v50a48 48 0 0 1-48 48h-20a48 48 0 0 1-48-48z"/>' +
    '<path class="taza-brillo" d="M76 104h14v44a28 28 0 0 0 14 24c-16-4-28-18-28-34z"/>' +
    '<ellipse cx="122" cy="92" rx="58" ry="11" class="cafe-liquido"/>' +
    '<g class="grano g1"><ellipse cx="34" cy="150" rx="13" ry="8.5" transform="rotate(-35 34 150)"/></g>' +
    '<g class="grano g2"><ellipse cx="222" cy="70" rx="12" ry="8" transform="rotate(30 222 70)"/></g>' +
    '<g class="grano g3"><ellipse cx="226" cy="168" rx="11" ry="7" transform="rotate(-20 226 168)"/></g>' +
    '</svg>';

  function pantallaInicio() {
    // Si algo falla al consultar, el inicio igual se muestra con el botón "Comenzar".
    return cargarUsuario().then(null, function () { estado.usuario = null; }).then(function () {
      return api('GET', '/fincas').then(function (f) { return (f || []).length; }, function () { return 0; });
    }).then(function (cantidad) {
      var conFincas = cantidad > 0;
      return [
        h('section', { class: 'hero', 'aria-labelledby': 'titulo-hero' },
          h('div', {},
            h('h1', { id: 'titulo-hero' }, TEXTOS.titulo),
            h('p', {}, TEXTOS.subtitulo),
            h('div', { class: 'acciones' },
              h('a', { class: 'boton boton-grande', href: '#/fincas' }, conFincas ? TEXTOS.botonConFincas : TEXTOS.botonNuevo))),
          h('div', { class: 'hero-arte' }, svg(ARTE_TAZA))),
        h('section', { 'aria-labelledby': 'titulo-pasos' },
          h('h2', { id: 'titulo-pasos' }, 'Así funciona'),
          h('ol', { class: 'pasos' }, TEXTOS.pasos.map(function (paso, i) {
            return h('li', { class: 'tarjeta paso' },
              h('span', { class: 'paso-numero', 'aria-hidden': 'true' }, String(i + 1)),
              h('div', {}, h('h3', {}, paso[0]), h('p', {}, paso[1])));
          })))
      ];
    });
  }

  // ---------------------------------------------------------------- pantalla: fincas
  function bloqueTelefono() {
    var seccion = h('section', { class: 'tarjeta', 'aria-labelledby': 'titulo-telefono' });
    function formulario(esCambio) {
      var boton = h('button', { class: 'boton', type: 'submit', 'data-escribe': true }, 'Guardar teléfono');
      var entrada = campo('telefono', 'Teléfono de WhatsApp', {
        type: 'tel', inputmode: 'tel', required: true, autocomplete: 'tel', placeholder: '573001234567',
        value: esCambio && estado.usuario ? estado.usuario.telefonoContacto : null,
        'aria-describedby': 'telefono-ayuda'
      }, 'Con el indicativo del país y sin espacios. Los avisos del calendario se programan para este número.');
      var form = h('form', {
        onsubmit: function (e) {
          e.preventDefault();
          var tel = L.normalizarTelefono(form.elements.telefono.value);
          if (!tel.valido) return avisar([tel.mensaje], 'error');
          var accion = estado.usuario
            ? function () { return api('PUT', '/usuarios/' + estado.usuario.idUsuario, { telefonoContacto: tel.valor }); }
            : function () { return api('POST', '/usuarios', { telefonoContacto: tel.valor }); };
          escribir(boton, accion, 'Teléfono guardado.').then(function (ok) { if (ok) mostrarRuta(); });
        }
      }, entrada, h('div', { class: 'acciones' }, boton));
      return form;
    }
    seccion.append(h('h2', { id: 'titulo-telefono' }, 'Teléfono para los avisos'));
    if (!estado.usuario) {
      seccion.append(h('p', { class: 'dato' }, 'Antes de registrar una finca, anota el teléfono donde quieres recibir los avisos.'));
      seccion.append(formulario(false));
    } else {
      var contenedor = h('div', {});
      var cambiar = h('button', { class: 'boton boton-secundario', type: 'button', 'data-escribe': true }, 'Cambiar teléfono');
      cambiar.addEventListener('click', function () { contenedor.replaceChildren(formulario(true)); aplicarEstadoRed(); });
      contenedor.append(
        h('p', { class: 'dato' }, 'Los avisos se programan para el ', h('strong', {}, estado.usuario.telefonoContacto), '.'),
        h('div', { class: 'acciones' }, cambiar));
      seccion.append(contenedor);
    }
    return seccion;
  }

  function tarjetaFinca(finca) {
    var tarjeta = h('li', {});
    function vista() {
      var editar = h('button', { class: 'boton boton-secundario', type: 'button', 'data-escribe': true }, 'Editar');
      var borrar = h('button', { class: 'boton boton-peligro', type: 'button', 'data-escribe': true }, 'Borrar');
      editar.addEventListener('click', function () { tarjeta.replaceChildren(edicion()); aplicarEstadoRed(); });
      borrar.addEventListener('click', function () {
        confirmar({
          titulo: '¿Borrar esta finca?',
          texto: 'Se borrará "' + finca.nombre + '" con sus cultivos, calendarios, avisos e historial. No se puede deshacer.',
          boton: 'Sí, borrar', peligro: true
        }).then(function (si) {
          if (!si) return;
          escribir(borrar, function () { return api('DELETE', '/fincas/' + finca.idFinca); }, 'Finca borrada.')
            .then(function (ok) { if (ok) mostrarRuta(); });
        });
      });
      return h('article', { class: 'tarjeta tarjeta-marca' },
        h('span', { class: 'tarjeta-icono', 'aria-hidden': 'true' }, '🌱'),
        h('div', {},
          h('h3', {}, finca.nombre),
          h('p', { class: 'dato' }, finca.ubicacion),
          h('div', { class: 'acciones' },
            h('a', { class: 'boton', href: '#/finca/' + finca.idFinca }, 'Ver cultivos'), editar, borrar)));
    }
    function edicion() {
      var guardar = h('button', { class: 'boton', type: 'submit', 'data-escribe': true }, 'Guardar cambios');
      var cancelar = h('button', { class: 'boton boton-secundario', type: 'button' }, 'Cancelar');
      cancelar.addEventListener('click', function () { tarjeta.replaceChildren(vista()); aplicarEstadoRed(); });
      var form = h('form', {
        onsubmit: function (e) {
          e.preventDefault();
          var cuerpo = { nombre: form.elements.nombre.value.trim(), ubicacion: form.elements.ubicacion.value.trim() };
          escribir(guardar, function () { return api('PUT', '/fincas/' + finca.idFinca, cuerpo); }, 'Finca actualizada.')
            .then(function (ok) { if (ok) mostrarRuta(); });
        }
      },
        campo('nombre', 'Nombre de la finca', { type: 'text', required: true, maxlength: 100, value: finca.nombre }),
        campo('ubicacion', 'Ubicación', { type: 'text', required: true, maxlength: 200, value: finca.ubicacion }),
        h('div', { class: 'acciones' }, guardar, cancelar));
      return h('article', { class: 'tarjeta' }, h('h3', {}, 'Editar finca'), form);
    }
    tarjeta.append(vista());
    return tarjeta;
  }

  function formularioFinca() {
    var boton = h('button', { class: 'boton', type: 'submit', 'data-escribe': true }, 'Registrar finca');
    var form = h('form', {
      onsubmit: function (e) {
        e.preventDefault();
        var cuerpo = { nombre: form.elements.nombre.value.trim(), ubicacion: form.elements.ubicacion.value.trim() };
        if (estado.usuario) cuerpo.idUsuario = estado.usuario.idUsuario;
        escribir(boton, function () { return api('POST', '/fincas', cuerpo); }, 'Finca registrada.')
          .then(function (ok) { if (ok) mostrarRuta(); });
      }
    },
      campo('nombre', 'Nombre de la finca', { type: 'text', required: true, maxlength: 100, placeholder: 'La Esmeralda' }),
      campo('ubicacion', 'Ubicación', { type: 'text', required: true, maxlength: 200, placeholder: 'Manizales' }),
      h('div', { class: 'acciones' }, boton));
    return h('section', { class: 'tarjeta', 'aria-labelledby': 'titulo-nueva-finca' },
      h('h2', { id: 'titulo-nueva-finca' }, 'Registrar una finca'), form);
  }

  function pantallaFincas() {
    return Promise.all([api('GET', '/fincas'), cargarUsuario()]).then(function (r) {
      var fincas = r[0] || [];
      var lista = fincas.length
        ? h('ul', { class: 'lista' }, fincas.map(tarjetaFinca))
        : h('p', { class: 'vacio' }, 'Todavía no hay fincas registradas.');
      return [
        h('h1', {}, 'Mis fincas'),
        bloqueTelefono(),
        h('section', { 'aria-labelledby': 'titulo-fincas' },
          h('h2', { id: 'titulo-fincas' }, 'Fincas registradas'), lista),
        estado.usuario
          ? formularioFinca()
          : h('p', { class: 'vacio' }, 'Guarda tu teléfono para poder registrar una finca.')
      ];
    });
  }

  // ---------------------------------------------------------------- pantalla: cultivos de una finca
  function datosCultivo(form) {
    return {
      tipoCultivo: form.elements.tipoCultivo.value,
      edadMeses: form.elements.edadMeses.value,
      fechaSiembra: form.elements.fechaSiembra.value
    };
  }

  function camposCultivo(valores) {
    var v = valores || {};
    var entradaTipo = campo('tipoCultivo', 'Tipo de cultivo', {
      type: 'text', required: true, maxlength: 100, list: 'tipos-cultivo', placeholder: 'Castillo',
      value: v.tipoCultivo || null
    });
    return [
      h('datalist', { id: 'tipos-cultivo' }, TIPOS_SUGERIDOS.map(function (t) { return h('option', { value: t }); })),
      entradaTipo,
      h('div', { class: 'fila' },
        campo('edadMeses', 'Edad del cultivo (meses)', {
          type: 'number', required: true, min: 0, max: 600, step: 1, inputmode: 'numeric',
          value: v.edadMeses !== undefined ? v.edadMeses : null
        }),
        campo('fechaSiembra', 'Fecha de siembra', {
          type: 'date', required: true, max: L.hoyLocal(),
          value: v.fechaSiembra ? String(v.fechaSiembra).slice(0, 10) : null
        }))
    ];
  }

  function tarjetaCultivo(cultivo, idFinca) {
    var elemento = h('li', {});
    function vista() {
      var editar = h('button', { class: 'boton boton-secundario', type: 'button', 'data-escribe': true }, 'Editar');
      var borrar = h('button', { class: 'boton boton-peligro', type: 'button', 'data-escribe': true }, 'Borrar');
      editar.addEventListener('click', function () { elemento.replaceChildren(edicion()); aplicarEstadoRed(); });
      borrar.addEventListener('click', function () {
        confirmar({
          titulo: '¿Borrar este cultivo?',
          texto: 'Se borrará "' + cultivo.tipoCultivo + '" con su calendario, avisos e historial. No se puede deshacer.',
          boton: 'Sí, borrar', peligro: true
        }).then(function (si) {
          if (!si) return;
          escribir(borrar, function () { return api('DELETE', '/cultivos/' + cultivo.idCultivo); }, 'Cultivo borrado.')
            .then(function (ok) { if (ok) mostrarRuta(); });
        });
      });
      return h('article', { class: 'tarjeta tarjeta-marca' },
        h('span', { class: 'tarjeta-icono', 'aria-hidden': 'true' }, '☕'),
        h('div', {},
          h('h3', {}, cultivo.tipoCultivo),
          h('p', { class: 'dato' }, 'Edad: ', L.edadLegible(cultivo.edadMeses), ' · Sembrado el ', L.fechaCorta(cultivo.fechaSiembra)),
          h('p', { class: 'dato' }, 'Estado de salud: ', cultivo.estadoSalud),
          h('div', { class: 'acciones' },
            h('a', { class: 'boton', href: '#/cultivo/' + cultivo.idCultivo }, 'Calendario e historial'), editar, borrar)));
    }
    function edicion() {
      var guardar = h('button', { class: 'boton', type: 'submit', 'data-escribe': true }, 'Guardar cambios');
      var cancelar = h('button', { class: 'boton boton-secundario', type: 'button' }, 'Cancelar');
      cancelar.addEventListener('click', function () { elemento.replaceChildren(vista()); aplicarEstadoRed(); });
      var form = h('form', {
        onsubmit: function (e) {
          e.preventDefault();
          var v = L.validarCultivo(datosCultivo(form));
          if (!v.valido) return avisar(v.errores, 'error');
          escribir(guardar, function () { return api('PUT', '/cultivos/' + cultivo.idCultivo, v.valor); }, 'Cultivo actualizado. Su calendario se recalculó.')
            .then(function (ok) { if (ok) mostrarRuta(); });
        }
      }, camposCultivo(cultivo), h('div', { class: 'acciones' }, guardar, cancelar));
      return h('article', { class: 'tarjeta' }, h('h3', {}, 'Editar cultivo'), form);
    }
    elemento.append(vista());
    return elemento;
  }

  function formularioCultivo(idFinca) {
    var boton = h('button', { class: 'boton', type: 'submit', 'data-escribe': true }, 'Registrar cultivo');
    var form = h('form', {
      onsubmit: function (e) {
        e.preventDefault();
        var v = L.validarCultivo(datosCultivo(form));
        if (!v.valido) return avisar(v.errores, 'error');
        escribir(boton, function () { return api('POST', '/fincas/' + idFinca + '/cultivos', v.valor); },
          'Cultivo registrado. Ya se calculó su calendario de fertilización.')
          .then(function (ok) { if (ok) mostrarRuta(); });
      }
    }, camposCultivo(null),
      h('p', { class: 'ayuda' }, 'Solo se piden estos tres datos. Para registrar el cultivo se necesita conexión a internet.'),
      h('div', { class: 'acciones' }, boton));
    return h('section', { class: 'tarjeta', 'aria-labelledby': 'titulo-nuevo-cultivo' },
      h('h2', { id: 'titulo-nuevo-cultivo' }, 'Registrar un cultivo'), form);
  }

  function pantallaFinca(idFinca) {
    return Promise.all([api('GET', '/fincas/' + idFinca), api('GET', '/fincas/' + idFinca + '/cultivos')]).then(function (r) {
      var finca = r[0];
      var cultivos = r[1] || [];
      return [
        h('p', { class: 'migas' }, h('a', { href: '#/fincas' }, '← Mis fincas')),
        h('h1', {}, finca.nombre),
        h('p', { class: 'dato' }, finca.ubicacion),
        h('section', { 'aria-labelledby': 'titulo-cultivos' },
          h('h2', { id: 'titulo-cultivos' }, 'Cultivos'),
          cultivos.length
            ? h('ul', { class: 'lista' }, cultivos.map(function (c) { return tarjetaCultivo(c, idFinca); }))
            : h('p', { class: 'vacio' }, 'Esta finca todavía no tiene cultivos.')),
        formularioCultivo(idFinca)
      ];
    });
  }

  // ---------------------------------------------------------------- pantalla: calendario e historial de un cultivo
  var SEMANA = ['L', 'M', 'M', 'J', 'V', 'S', 'D'];

  /** Calendario de un mes con los días de aplicación marcados, detalle del día elegido y lista de próximas. */
  function calendarioVisual(filas) {
    var porFecha = L.agruparPorFecha(filas);
    var fechas = Object.keys(porFecha).sort();
    var hoy = L.hoyLocal();
    var proxima = fechas.filter(function (f) { return f >= hoy; })[0] || fechas[0];
    var vista = L.mesDeFecha(proxima) || L.mesDeFecha(hoy);
    var seleccion = proxima;

    var titulo = h('h3', { class: 'cal-titulo', 'aria-live': 'polite' });
    var anterior = h('button', { class: 'cal-nav', type: 'button', 'aria-label': 'Mes anterior' }, '‹');
    var siguiente = h('button', { class: 'cal-nav', type: 'button', 'aria-label': 'Mes siguiente' }, '›');
    var irHoy = h('button', { class: 'cal-hoy', type: 'button' }, 'Hoy');
    var semanas = h('div', { class: 'cal-semanas', 'aria-hidden': 'true' }, SEMANA.map(function (d) { return h('span', { class: 'cal-semana' }, d); }));
    var rejilla = h('div', { class: 'cal-rejilla', role: 'group', 'aria-label': 'Días del mes' });
    var detalle = h('div', { class: 'cal-detalle', 'aria-live': 'polite' });

    function pintarDetalle() {
      var items = seleccion ? porFecha[seleccion] : null;
      if (!items) {
        detalle.className = 'cal-detalle sin-seleccion';
        detalle.replaceChildren('Toca un día marcado en verde para ver qué aplicar.');
        return;
      }
      detalle.className = 'cal-detalle';
      detalle.replaceChildren(
        h('h3', {}, L.fechaLarga(seleccion), h('span', { class: 'chip' }, L.textoFaltan(L.diasEntre(hoy, seleccion)))),
        h('ul', {}, items.map(function (f) { return h('li', {}, h('strong', {}, f.insumo || 'Aplicación'), f.cantidad ? ' · ' + f.cantidad : ''); })));
    }

    function pintar() {
      var mes = L.construirMes(vista.anio, vista.mes, porFecha, hoy);
      titulo.textContent = mes.titulo;
      rejilla.replaceChildren.apply(rejilla, [].concat.apply([], mes.semanas).map(function (celda) {
        if (!celda) return h('span', { class: 'cal-vacio', 'aria-hidden': 'true' });
        var clases = 'cal-dia' + (celda.esHoy ? ' es-hoy' : '');
        if (!celda.aplicaciones) return h('span', { class: clases }, String(celda.dia));
        var elegido = celda.fecha === seleccion;
        var boton = h('button', {
          class: clases + (celda.fecha === proxima ? ' proxima' : ''),
          type: 'button',
          'aria-pressed': elegido ? 'true' : 'false',
          'aria-label': L.fechaLarga(celda.fecha) + ': ' + celda.aplicaciones + (celda.aplicaciones === 1 ? ' aplicación' : ' aplicaciones')
        }, String(celda.dia), h('span', { class: 'cal-punto', 'aria-hidden': 'true' }));
        boton.addEventListener('click', function () { seleccion = celda.fecha; pintar(); });
        return boton;
      }));
      rejilla.classList.remove('cal-anim');
      void rejilla.offsetWidth; // reinicia la animación al cambiar de mes
      rejilla.classList.add('cal-anim');
      pintarDetalle();
    }

    anterior.addEventListener('click', function () { vista = L.sumarMes(vista, -1); pintar(); });
    siguiente.addEventListener('click', function () { vista = L.sumarMes(vista, 1); pintar(); });
    irHoy.addEventListener('click', function () { vista = L.mesDeFecha(hoy); pintar(); });
    pintar();

    var proximas = h('ul', { class: 'proximas', 'aria-label': 'Todas las aplicaciones' }, filas.map(function (f) {
      var fecha = L.soloFecha(f.fechaAplicacion);
      var et = L.etiquetaFecha(fecha);
      return h('li', { class: 'proxima-fila' },
        h('div', { class: 'etiqueta-fecha', 'aria-hidden': 'true' }, h('strong', {}, String(et.dia)), h('span', {}, et.mes)),
        h('div', { class: 'proxima-texto' },
          h('strong', {}, f.insumo || '—'),
          h('span', {}, L.fechaCorta(fecha) + (f.cantidad ? ' · ' + f.cantidad : ''))),
        h('span', { class: 'chip' }, L.textoFaltan(L.diasEntre(hoy, fecha))));
    }));

    return h('div', { class: 'cal-layout' },
      h('div', { class: 'cal' },
        h('div', { class: 'cal-cabecera' }, anterior, titulo, irHoy, siguiente),
        semanas, rejilla, detalle),
      h('div', { class: 'cal-lado' },
        h('h3', { class: 'cal-lista-titulo' }, 'Próximas aplicaciones'),
        proximas));
  }

  function seccionCalendario(idCultivo) {
    var seccion = h('section', { class: 'tarjeta', 'aria-labelledby': 'titulo-calendario' },
      h('h2', { id: 'titulo-calendario' }, 'Calendario de fertilización'),
      h('p', { class: 'cargando' }, 'Cargando...'));
    api('GET', '/cultivos/' + idCultivo + '/calendario').then(function (datos) {
      var filas = (datos && datos.calendario) || [];
      var contenido = filas.length
        ? calendarioVisual(filas)
        : h('p', { class: 'vacio' },
          'No hay aplicaciones próximas. Puede que ya hayan pasado todas o que el sistema no tenga reglas para este tipo de cultivo.');
      seccion.replaceChildren(h('h2', { id: 'titulo-calendario' }, 'Calendario de fertilización'), contenido,
        h('p', { class: 'ayuda' }, 'Solo se muestran las aplicaciones de hoy en adelante. El sistema programa un aviso una semana antes y otro el mismo día de cada aplicación.'));
    }).catch(function (error) {
      seccion.replaceChildren(h('h2', { id: 'titulo-calendario' }, 'Calendario de fertilización'),
        h('p', { class: 'vacio' }, error.lineas ? error.lineas[0] : 'No se pudo cargar el calendario.'));
    });
    return seccion;
  }

  function seccionHistorial(idCultivo) {
    var lista = h('div', {}, h('p', { class: 'cargando' }, 'Cargando...'));
    function cargar() {
      return api('GET', '/cultivos/' + idCultivo + '/historial').then(function (datos) {
        var registros = (datos && datos.historial) || [];
        lista.replaceChildren(registros.length
          ? h('ul', { class: 'historial' }, registros.map(function (t) { return h('li', {}, t); }))
          : h('p', { class: 'vacio' }, 'Aún no hay labores anotadas.'));
      }).catch(function (error) {
        lista.replaceChildren(h('p', { class: 'vacio' }, error.lineas ? error.lineas[0] : 'No se pudo cargar el historial.'));
      });
    }
    cargar();
    var boton = h('button', { class: 'boton', type: 'submit', 'data-escribe': true }, 'Anotar labor');
    var form = h('form', {
      onsubmit: function (e) {
        e.preventDefault();
        var reg = L.componerRegistro(form.elements.dia.value, form.elements.que.value);
        if (!reg.valido) return avisar([reg.mensaje], 'error');
        escribir(boton, function () { return api('POST', '/cultivos/' + idCultivo + '/historial', { registro: reg.valor }); }, 'Labor anotada.')
          .then(function (ok) { if (ok) { form.reset(); cargar(); } });
      }
    },
      h('div', { class: 'fila fila-historial' },
        campo('dia', 'Día', { type: 'number', required: true, min: 1, step: 1, inputmode: 'numeric' }),
        campo('que', 'Se aplicó', { type: 'text', required: true, maxlength: 200, placeholder: 'Urea' })),
      h('p', { class: 'ayuda' }, 'Se guarda como "Día 15: Se aplicó Urea".'),
      h('div', { class: 'acciones' }, boton));
    return h('section', { class: 'tarjeta', 'aria-labelledby': 'titulo-historial' },
      h('h2', { id: 'titulo-historial' }, 'Historial de aplicaciones'), lista, form);
  }

  function pantallaCultivo(idCultivo) {
    return api('GET', '/cultivos/' + idCultivo).then(function (cultivo) {
      return [
        h('p', { class: 'migas' }, h('a', { href: '#/finca/' + cultivo.idFinca }, '← Cultivos de la finca')),
        h('h1', {}, cultivo.tipoCultivo),
        h('p', { class: 'dato' }, 'Edad: ', L.edadLegible(cultivo.edadMeses), ' · Sembrado el ', L.fechaCorta(cultivo.fechaSiembra)),
        seccionCalendario(idCultivo),
        seccionHistorial(idCultivo)
      ];
    });
  }

  // ---------------------------------------------------------------- rutas
  var generacion = 0;

  function marcarMenu(seccion) {
    document.querySelectorAll('[data-nav]').forEach(function (a) {
      if (a.dataset.nav === seccion) a.setAttribute('aria-current', 'page');
      else a.removeAttribute('aria-current');
    });
  }

  function mostrarRuta() {
    var miGeneracion = ++generacion;
    var ruta = (window.location.hash || '#/').replace(/^#/, '');
    var m;
    var pantalla;
    var seccion = 'fincas';
    if ((m = /^\/finca\/(\d+)$/.exec(ruta))) pantalla = pantallaFinca(m[1]);
    else if ((m = /^\/cultivo\/(\d+)$/.exec(ruta))) pantalla = pantallaCultivo(m[1]);
    else if (ruta === '/fincas') pantalla = pantallaFincas();
    else { pantalla = pantallaInicio(); seccion = 'inicio'; }
    marcarMenu(seccion);

    app.replaceChildren(h('p', { class: 'cargando' }, 'Cargando...'));
    pantalla.then(function (nodos) {
      if (miGeneracion !== generacion) return;
      nodos.forEach(function (nodo, i) {
        if (nodo && nodo.classList) { nodo.classList.add('entra'); nodo.style.setProperty('--i', i); }
      });
      app.replaceChildren.apply(app, nodos);
      aplicarEstadoRed();
      window.scrollTo(0, 0);
    }).catch(function (error) {
      if (miGeneracion !== generacion) return;
      var reintentar = h('button', { class: 'boton', type: 'button' }, 'Reintentar');
      reintentar.addEventListener('click', mostrarRuta);
      app.replaceChildren(h('section', { class: 'tarjeta' },
        h('h2', {}, 'No se pudo cargar esta pantalla'),
        (error && error.lineas ? error.lineas : ['Ocurrió un error inesperado.']).map(function (l) { return h('p', {}, l); }),
        h('div', { class: 'acciones' }, reintentar, h('a', { class: 'boton boton-secundario', href: '#/' }, 'Ir al inicio'))));
    });
  }

  window.addEventListener('hashchange', mostrarRuta);
  aplicarEstadoRed();
  mostrarRuta();
})();
