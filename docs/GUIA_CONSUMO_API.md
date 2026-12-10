# Guía de consumo de la API (SDGCC-73)

Para quien construye la interfaz (SDGCC-74). Todo está en español y sigue el **Contrato de API** del proyecto.

- **Base URL (desarrollo):** `http://localhost:5172` (también `https://localhost:7125`)
- **Documentación interactiva:** `http://localhost:5172/docs` (solo en Development)
- **Formato:** JSON, propiedades en `camelCase`. Enviar siempre `Content-Type: application/json`.
- **Fechas:** al enviar, `"2025-01-15"`. Al recibir una fecha de cultivo llega `"2025-01-15T00:00:00"`;
  en el calendario llega `"2025-02-14"` (solo fecha).
- **Autenticación:** no hay (el contrato no la define). Por eso el dueño de una finca se indica con `idUsuario`.
- **CORS:** los orígenes permitidos se configuran en `Cors:Origenes` (`appsettings.json`). Por defecto
  `http://localhost:5173` y `http://localhost:3000`. Si la interfaz corre en otro puerto, agregarlo ahí.

## Formato de errores (siempre el mismo)

```json
{ "mensaje": "La finca 99 no existe." }
```

Errores de validación (400) traen además el detalle por campo:

```json
{
  "mensaje": "Datos inválidos o faltantes.",
  "errores": {
    "nombre": [ "El nombre de la finca es obligatorio." ],
    "ubicacion": [ "La ubicación de la finca es obligatoria." ]
  }
}
```

| Código | Cuándo |
|---|---|
| 200 / 201 / 202 / 204 | Éxito (ver cada endpoint) |
| 400 | Datos inválidos o faltantes; cultivo no sano al pedir calendario; usuario inexistente al crear finca |
| 404 | El recurso no existe |
| 500 | Error inesperado: `{ "mensaje": "Ocurrió un error inesperado..." }` (el detalle queda en el log del servidor) |

La interfaz solo necesita mostrar `mensaje`; si existe `errores`, marcar cada campo.

## Flujo típico del caficultor

1. `POST /api/v1/usuarios` — registrar el teléfono (a ese número llegan los avisos de WhatsApp).
2. `POST /api/v1/fincas` — registrar la finca.
3. `POST /api/v1/fincas/{fincaId}/cultivos` — registrar el cultivo (**solo 3 datos**). Al guardarse, el sistema
   calcula su calendario y programa las alertas.
4. `GET /api/v1/cultivos/{id}/calendario` — mostrar fechas, insumos y cantidades.
5. `POST /api/v1/cultivos/{id}/historial` — anotar lo que se aplicó (`"Día X: Se aplicó Y"`).
6. `GET /api/v1/cultivos/{id}/historial` — ver lo anotado.

> RNF-02: registrar un cultivo exige conexión a internet. La interfaz debe avisar si no hay red
> (la API no puede saberlo).

## Usuarios

| Método y ruta | Cuerpo | Respuesta |
|---|---|---|
| `GET /api/v1/usuarios` | — | `200` `[ { "idUsuario": 1, "telefonoContacto": "573001234567" } ]` |
| `GET /api/v1/usuarios/{id}` | — | `200` usuario · `404` |
| `POST /api/v1/usuarios` | `{ "telefonoContacto": "573001234567" }` | `201` usuario · `400` (7 a 15 dígitos, `+` opcional) |
| `PUT /api/v1/usuarios/{id}` | igual al POST | `200` · `400` · `404` |

> Para que WhatsApp entregue, el teléfono va con indicativo de país y sin espacios (Colombia: `57300...`).

## Fincas

Objeto: `{ "idFinca": 1, "idUsuario": 1, "nombre": "La Esmeralda", "ubicacion": "Manizales" }`

| Método y ruta | Cuerpo | Respuesta |
|---|---|---|
| `GET /api/v1/fincas` | — | `200` lista. Opcional `?idUsuario=1` para filtrar por dueño |
| `POST /api/v1/fincas` | `{ "nombre": "...", "ubicacion": "..." }` (+ `idUsuario` opcional) | `201` finca + cabecera `Location` · `400` |
| `GET /api/v1/fincas/{id}` | — | `200` · `404` |
| `PUT /api/v1/fincas/{id}` | `{ "nombre": "...", "ubicacion": "..." }` | `200` · `400` · `404` |
| `DELETE /api/v1/fincas/{id}` | — | `204` · `404`. **Borra también sus cultivos** |

Si se omite `idUsuario` al crear, la finca queda a nombre del primer usuario registrado
(y si no hay usuarios, responde `400` pidiendo crear uno).

## Cultivos

Objeto:
```json
{ "idCultivo": 1, "idFinca": 1, "tipoCultivo": "Castillo", "edadMeses": 12,
  "fechaSiembra": "2025-01-15T00:00:00", "estadoSalud": "Sano" }
```

| Método y ruta | Cuerpo | Respuesta |
|---|---|---|
| `GET /api/v1/fincas/{fincaId}/cultivos` | — | `200` lista · `404` si la finca no existe |
| `POST /api/v1/fincas/{fincaId}/cultivos` | `{ "tipoCultivo": "Castillo", "edadMeses": 12, "fechaSiembra": "2025-01-15" }` | `201` + `Location` · `400` · `404` |
| `GET /api/v1/cultivos/{id}` | — | `200` · `404` |
| `PUT /api/v1/cultivos/{id}` | mismo cuerpo que el POST (los 3 datos) | `200` · `400` · `404`. Recalcula el calendario si cambia tipo, edad o fecha |
| `DELETE /api/v1/cultivos/{id}` | — | `204` · `404`. Borra calendario, alertas e historial |

Reglas de validación (RN-01): los **tres** datos son obligatorios; `edadMeses` entre 0 y 600; `tipoCultivo` hasta
100 caracteres; `fechaSiembra` no puede ser futura. `estadoSalud` lo fija el sistema en `"Sano"` (MVP, solo cultivos sanos).

## Calendario

`GET /api/v1/cultivos/{id}/calendario`

```json
{ "calendario": [
    { "fechaAplicacion": "2025-03-16", "insumo": "Fertilizante demo A", "cantidad": "0.5 kg" }
] }
```

- `cantidad` es **texto** con su unidad (`"0.5 kg"`); mostrarlo tal cual.
- Ordenado por fecha. Solo trae aplicaciones de hoy en adelante.
- Lista vacía = el sistema no tiene reglas para ese tipo de cultivo (no es un error).
- `404` si el cultivo no existe; `400` si no está sano.
- No incluye precios ni presupuesto (D-03).

## Historial

| Método y ruta | Cuerpo | Respuesta |
|---|---|---|
| `GET /api/v1/cultivos/{id}/historial` | — | `200` `{ "historial": [ "Día 15: Se aplicó Urea" ] }` · `404` |
| `POST /api/v1/cultivos/{id}/historial` | `{ "registro": "Día 15: Se aplicó Urea" }` | `201` `{ "mensaje": "Registro añadido con éxito", "registro": "..." }` · `400` formato · `404` |

Formato obligatorio: `Día <número>: Se aplicó <texto>` (RN-04). Es una lista de texto plano: sin gráficas ni PDF.

## Notificaciones (uso interno, no lo llama la interfaz)

| Método y ruta | Quién lo llama | Respuesta |
|---|---|---|
| `POST /api/v1/notificaciones/despachar` | Una tarea programada, **una vez al día** | `202` `{ "mensaje": "Notificaciones encoladas para envío", "encoladas": 3, "enviadas": 2, "pendientes": 1 }` |
| `GET /api/v1/notificaciones/webhook-estado` | Meta, al registrar el webhook (verificación) | `200` devuelve el `hub.challenge` · `403` token incorrecto |
| `POST /api/v1/notificaciones/webhook-estado` | Meta, cada vez que cambia el estado de un mensaje | `200` `{ "mensaje": "Estado de notificación actualizado", "actualizadas": 1, "noEncontradas": 0 }` |

Estados de una notificación (`EstadoEnvio`): `Pendiente → Enviado → Entregado → Leido`, o `Fallido`.
Solo las `Pendiente` se reintentan en el siguiente despacho.
