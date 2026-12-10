# Interfaz web: qué hay y cómo personalizarla

La interfaz vive en `wwwroot/` y la sirve la propia API. No tiene dependencias ni paso de compilación: se edita el archivo, se guarda y se recarga la página (Ctrl + F5).

## Qué incluye

| Mejora | Dónde está |
|---|---|
| Pantalla de inicio con botón **Comenzar** (primera vez) o **Entrar a mis fincas** (si ya hay fincas) | `app.js`: `pantallaInicio()` y `TEXTOS` |
| Calendario de mes con los días de aplicación marcados, detalle del día y lista de próximas | `app.js`: `calendarioVisual()`; fechas en `logica.js` |
| Animaciones de entrada, tarjetas que se elevan, botones que reaccionan, taza con vapor | `estilos.css` |
| Avisos tipo tarjeta (éxito en verde, error en rojo) que se pausan al pasar el cursor | `app.js`: `avisar()`; `estilos.css`: `.mensaje` |
| Ventana de confirmación para borrar, en lugar del cuadro gris del navegador | `app.js`: `confirmar()` |
| Adaptada al celular (probada a 360 px, botones de al menos 44 px) | `estilos.css`: bloque "Celular" |
| Menú superior con Inicio y Mis fincas | `index.html` |

Todo lo que ya existía sigue igual: el bloqueo sin conexión (RNF-02, botones con `data-escribe`), el texto siempre insertado como texto (nunca como HTML) y las rutas `#/finca/ID` y `#/cultivo/ID`. Hay una ruta nueva, `#/fincas`, y `#/` ahora es el inicio.

## Cómo personalizar (sin tocar la lógica)

**Colores, bordes y tipografía.** Edita las variables al inicio de `estilos.css` (bloque `:root`):

| Variable | Qué cambia |
|---|---|
| `--cafe`, `--cafe-oscuro`, `--cafe-claro` | Barra superior, botones y fondos suaves |
| `--verde`, `--verde-claro` | Días con aplicación, avisos de éxito, pasos |
| `--rojo`, `--rojo-fondo` | Errores y botón de borrar |
| `--fondo`, `--superficie`, `--texto`, `--suave`, `--borde` | Fondo de la página, tarjetas y textos |
| `--radio`, `--radio-chico` | Qué tan redondeadas son las tarjetas y los botones |
| `--fuente`, `--fuente-titulo` | Letra del texto y de los títulos |
| `--rapido`, `--medio`, `--lento` | Velocidad de las animaciones (sube los valores para hacerlas más lentas) |

**Textos del inicio.** En `app.js`, el objeto `TEXTOS` (título, subtítulo, textos de los botones y los tres pasos).

**Duración de los avisos.** En `app.js`, `DURACION_EXITO` y `DURACION_ERROR`, en milisegundos.

**Tipos de cultivo sugeridos.** En `app.js`, `TIPOS_SUGERIDOS`.

**Dibujo de la taza.** En `app.js`, `ARTE_TAZA` es un SVG; los colores salen de las clases `.taza`, `.cafe-liquido`, `.grano` y `.vapor` en `estilos.css`.

**Logo y nombre.** En `index.html`, dentro de `<header class="barra">`.

**Animaciones.** Si alguien tiene activada la opción "reducir movimiento" en su dispositivo, se apagan solas. No hace falta tocar nada.

## Pruebas

- Lógica de fechas y calendario: `node --test Tests/Interfaz/logica.test.mjs` (12 pruebas).
- Que la API sirva la página: las pruebas de .NET `InterfazWebTests`. No cambian mientras los archivos se sigan llamando `index.html`, `estilos.css`, `logica.js` y `app.js`.
- Lo visual se revisa a mano: `dotnet run` y abrir `http://localhost:5172/`, en pantalla grande y con el modo celular de las herramientas del navegador (F12).
