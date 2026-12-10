# Guía de ejecución para el piloto (SDGCC-80)

Cómo dejar la API corriendo con datos de demostración y mandar un WhatsApp de verdad.

## 1. Requisitos

- SDK de .NET: el indicado en `global.json` (`dotnet --version` debe coincidir).
- Herramienta de migraciones: `dotnet tool restore` (instala `dotnet-ef` del manifiesto).
- Para probar WhatsApp real: una cuenta de Meta for Developers con la app de WhatsApp Business (ver sección 5).

## 2. Primera vez (base de datos + datos demo)

```bash
git clone https://github.com/JhonatanGC12/sistema_gestion_cafetera.git
cd sistema_gestion_cafetera
git checkout develop
dotnet tool restore
cp .env.template .env            # y completar las credenciales de Meta (sección 5)

# Crea la base SQLite (sistema_cafetero.db) con todas las migraciones y carga el catálogo de demostración
Seed__CargarCatalogo=true dotnet run
```

(En Windows PowerShell: `$env:Seed__CargarCatalogo="true"; dotnet run`.)
En el log debe aparecer `Catalogo cargado: ...`. Las siguientes veces basta `dotnet run` (la carga es idempotente).

> Los insumos y reglas de `Infrastructure/Seed/CatalogoFertilizacion.json` son **provisionales** (no son
> recomendación agronómica). Datos los reemplaza con el caso maestro del stakeholder (SDGCC-55/58).

## 3. Recorrido de la demo

Abrir `sistema_gestion_cafetera.flujo.http` (VS Code con la extensión *REST Client*, o Visual Studio) y ejecutar
los pasos de arriba hacia abajo: usuario → finca → cultivo → calendario → historial → despachar.

- Documentación interactiva: `http://localhost:5172/docs`.
- Tipos de cultivo con reglas en el catálogo demo: `Castillo` y `Caturra`.
- Para ver alertas "de hoy" en la demo: registrar el cultivo con una `fechaSiembra` tal que
  `fechaSiembra + diasDesdeSiembra` caiga entre hoy y los próximos 7 días (ver las reglas del JSON), y llamar a
  `POST /api/v1/notificaciones/despachar`.

## 4. Despacho diario (RN-03)

El contrato pide invocar `POST /api/v1/notificaciones/despachar` **una vez al día**. La API no se programa sola;
lo dispara una tarea del sistema operativo, por ejemplo a las 7:00 a. m.:

- Linux/macOS (`crontab -e`): `0 7 * * * curl -s -X POST http://localhost:5172/api/v1/notificaciones/despachar`
- Windows: Programador de tareas → acción `curl.exe -s -X POST http://localhost:5172/api/v1/notificaciones/despachar`.

Si un día no se invoca, no se pierde nada: el siguiente despacho envía también las alertas atrasadas.

## 5. WhatsApp (Meta Cloud API)

Variables en `.env` (nunca se suben a GitHub; `.env` está en `.gitignore`):

```
WhatsApp__ApiUrl=https://graph.facebook.com/v20.0/
WhatsApp__PhoneNumberId=<ID del número de teléfono de WhatsApp Business>
WhatsApp__AccessToken=<token de acceso>
WhatsApp__WebhookVerifyToken=<texto cualquiera que tú inventes>
WhatsApp__AppSecret=<App Secret de la app de Meta; activa la validación de firma del webhook>
```

Webhook (para saber si el mensaje llegó):

1. Exponer la API a internet (en pruebas: `ngrok http 5172`).
2. En el panel de Meta → WhatsApp → Configuración → Webhook: URL
   `https://<tu-dominio>/api/v1/notificaciones/webhook-estado` y el mismo `WebhookVerifyToken` del `.env`.
3. Suscribirse al campo `messages`.

Limitaciones que conviene conocer (verificar en la documentación vigente de Meta antes del piloto):

- Un número de **prueba** de Meta solo puede escribir a teléfonos agregados como destinatarios de prueba.
- Un mensaje de texto libre solo se entrega dentro de las 24 horas posteriores a que el usuario escribió al
  número de la empresa. Para avisos que inicia el sistema (como estos recordatorios) Meta exige **plantillas
  aprobadas**. Hoy el despacho envía texto libre; para producción hay que pasar a plantillas
  (`IWhatsAppService.EnviarPlantillaAsync` existe pero aún sin parámetros). Esto lo cubre la decisión de
  financiamiento de notificaciones (SDGCC-84).

## 6. Pruebas

```bash
dotnet test sistema_gestion_cafetera.csproj
```

Las pruebas no llaman a Meta ni tocan `sistema_cafetero.db`: usan una base temporal y un WhatsApp falso.

## 7. Problemas frecuentes

| Síntoma | Causa y solución |
|---|---|
| `POST /despachar` responde 202 pero `enviadas: 0` | Faltan credenciales de Meta o el usuario no tiene teléfono. La notificación queda `Pendiente` y se reintenta |
| `GET /calendario` devuelve lista vacía | No hay reglas para ese `tipoCultivo` (cargar el catálogo) o todas las aplicaciones ya pasaron |
| Error al crear la base: `no such column` | Falta aplicar migraciones: `dotnet ef database update` |
| El navegador bloquea la llamada (CORS) | Agregar el origen de la interfaz en `Cors:Origenes` |
| La página `http://localhost:5172/` da 404 | Se está ejecutando una compilación sin la carpeta `wwwroot/`. Lanzar con `dotnet run` desde la raíz del proyecto. La interfaz de `wwwroot` es del mismo origen que la API y no necesita CORS |
