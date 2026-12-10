/* SDGCC-74 · Interfaz web de la Guía Cafetera.
   JavaScript sin dependencias ni paso de compilación; la sirve la propia API desde wwwroot.
   Pantallas: fincas (con teléfono de contacto), cultivos de una finca, y por cultivo su calendario e historial.
   Contrato de la API: docs/GUIA_CONSUMO_API.md. */
(function () {
  'use strict';

  var L = window.GuiaLogica;
  var API = '/api/v1';
  var TIPOS_SUGERIDOS = ['Castillo', 'Caturra'];
  var app = document.getElementById('app');
  var estado = { usuario: null };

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

  function campo(id, etiqueta, atributosInput, ayuda) {
    var entrada = h('input', Object.assign({ id: id, name: id }, atributosInput));
    return h('div', { class: 'campo' },
      h('label', { for: id }, etiqueta),
      entrada,
      ayuda ? h('span', { class: 'ayuda', id: id + '-ayuda' }, ayuda) : null);
  }

  // ---------------------------------------------------------------- mensajes y red
  function avisar(lineas, tipo) {
    var cuerpo = [].concat(lineas);
    var caja = document.getElementById('mensajes');
    var cerrar = h('button', { type: 'button', 'aria-label': 'Cerrar mensaje' }, 'Cerrar');
    var texto = h('div', {},
      h('p', {}, cuerpo[0]),
      cuerpo.length > 1 ? h('ul', {}, cuerpo.slice(1).map(function (l) { return h('li', {}, l); })) : null);
    var mensaje = h('div', { class: 'mensaje' + (tipo === 'error' ? ' mensaje-error' : '') }, texto, cerrar);
    var quitar = function () { mensaje.remove(); };
    cerrar.addEventListener('click', quitar);
    caja.append(mensaje);
    setTimeout(quitar, tipo === 'error' ? 12000 : 5000);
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
        if (!window.confirm('¿Borrar la finca "' + finca.nombre + '"? También se borrarán sus cultivos, calendarios, avisos e historial.')) return;
        escribir(borrar, function () { return api('DELETE', '/fincas/' + finca.idFinca); }, 'Finca borrada.')
          .then(function (ok) { if (ok) mostrarRuta(); });
      });
      return h('article', { class: 'tarjeta' },
        h('h3', {}, finca.nombre),
        h('p', { class: 'dato' }, finca.ubicacion),
        h('div', { class: 'acciones' },
          h('a', { class: 'boton', href: '#/finca/' + finca.idFinca }, 'Ver cultivos'), editar, borrar));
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
        if (!window.confirm('¿Borrar el cultivo "' + cultivo.tipoCultivo + '"? También se borrarán su calendario, avisos e historial.')) return;
        escribir(borrar, function () { return api('DELETE', '/cultivos/' + cultivo.idCultivo); }, 'Cultivo borrado.')
          .then(function (ok) { if (ok) mostrarRuta(); });
      });
      return h('article', { class: 'tarjeta' },
        h('h3', {}, cultivo.tipoCultivo),
        h('p', { class: 'dato' }, 'Edad: ', L.edadLegible(cultivo.edadMeses), ' · Sembrado el ', L.fechaCorta(cultivo.fechaSiembra)),
        h('p', { class: 'dato' }, 'Estado de salud: ', cultivo.estadoSalud),
        h('div', { class: 'acciones' },
          h('a', { class: 'boton', href: '#/cultivo/' + cultivo.idCultivo }, 'Calendario e historial'), editar, borrar));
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
        h('p', { class: 'migas' }, h('a', { href: '#/' }, '← Mis fincas')),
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
  function seccionCalendario(idCultivo) {
    var seccion = h('section', { class: 'tarjeta', 'aria-labelledby': 'titulo-calendario' },
      h('h2', { id: 'titulo-calendario' }, 'Calendario de fertilización'),
      h('p', { class: 'cargando' }, 'Cargando...'));
    api('GET', '/cultivos/' + idCultivo + '/calendario').then(function (datos) {
      var filas = (datos && datos.calendario) || [];
      var contenido;
      if (!filas.length) {
        contenido = h('p', { class: 'vacio' },
          'No hay aplicaciones próximas. Puede que ya hayan pasado todas o que el sistema no tenga reglas para este tipo de cultivo.');
      } else {
        contenido = h('div', { class: 'tabla-caja' }, h('table', {},
          h('thead', {}, h('tr', {}, h('th', { scope: 'col' }, 'Fecha'), h('th', { scope: 'col' }, 'Insumo'), h('th', { scope: 'col' }, 'Cantidad'))),
          h('tbody', {}, filas.map(function (f) {
            return h('tr', {}, h('td', {}, L.fechaCorta(f.fechaAplicacion)), h('td', {}, f.insumo || '—'), h('td', {}, f.cantidad || '—'));
          }))));
      }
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

  function mostrarRuta() {
    var miGeneracion = ++generacion;
    var ruta = (window.location.hash || '#/').replace(/^#/, '');
    var m;
    var pantalla;
    if ((m = /^\/finca\/(\d+)$/.exec(ruta))) pantalla = pantallaFinca(m[1]);
    else if ((m = /^\/cultivo\/(\d+)$/.exec(ruta))) pantalla = pantallaCultivo(m[1]);
    else pantalla = pantallaFincas();

    app.replaceChildren(h('p', { class: 'cargando' }, 'Cargando...'));
    pantalla.then(function (nodos) {
      if (miGeneracion !== generacion) return;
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
