# Guía Cafetera · v1.0.0

| Campo | Contenido |
|---|---|
| **Versión y fecha** | v1.0.0 · fecha de la etiqueta en `main` (ver *Releases* en GitHub) |
| **Responsable de la release** | Juan David Marín Gómez (rol de Integración): fusión de `develop` a `main` y etiqueta |
| **Equipo** | EMG Company: Jhonatan Alejandro Galindo Castañeda, Emanuel Gómez Franco, Juan David Marín Gómez |

## Incluye
- **RF-01 · Fincas y cultivos:** crear, consultar, editar y borrar fincas y cultivos; el cultivo exige tipo, edad y fecha de siembra (RN-01). Los usuarios se crean, consultan y actualizan.
- **RF-02 · Calendario de fertilización:** fechas, insumo y cantidad con su unidad, calculados desde reglas en base de datos; sin precios ni presupuesto.
- **RF-03 · Avisos por WhatsApp:** dos por aplicación, una semana antes y el mismo día; reintento de los pendientes y seguimiento del estado de entrega por webhook.
- **RF-04 · Historial de aplicaciones** en texto plano («Día X: Se aplicó Y»).
- **Interfaz web** servida por la API en `/`: lista de fincas con editar y borrar, cultivos de cada finca, calendario e historial; bloquea las escrituras sin conexión (RNF-02).
- Documentación interactiva de la API (`/docs`, solo en Development), errores con formato uniforme y CORS configurable.
- 278 pruebas automatizadas de .NET, incluido el caso maestro y 7 pruebas de Node para la lógica de la interfaz, con integración continua en GitHub Actions.

## Fuera de esta versión
Autenticación de usuarios, despliegue en un servidor, plantillas de WhatsApp aprobadas, estructura del historial por insumo o fecha, precios, PDF y gráficas. El detalle y la prioridad están en [`BACKLOG_PENDIENTE.md`](BACKLOG_PENDIENTE.md).

## Problemas conocidos
- El catálogo de fertilización es **de demostración**: los datos no son recomendación agronómica.
- El caso de prueba maestro se basa en una publicación pública de Cenicafé (plan de levante, Avance Técnico 423), por indicación de la docente, y cubre solo los primeros 18 meses del cultivo. No hay validación de un agrónomo del proyecto (ver `docs/CASO_MAESTRO.md`).
- Para cultivos en producción, el calendario cuenta las fechas desde la siembra y no desde la última aplicación real.
- Los avisos se envían como **texto libre**: Meta solo lo entrega dentro de las 24 horas posteriores a que el usuario escribió al número; en producción exige plantillas aprobadas.
- El envío a un celular real con caficultores no está verificado (SDGCC-83).
- No hay inicio de sesión: la interfaz usa el primer usuario registrado.
- El despacho de avisos depende de una tarea programada del sistema operativo que llame una vez al día a `POST /api/v1/notificaciones/despachar`.

## Cómo ejecutar
Ver el [`README.md`](../README.md) y [`docs/GUIA_PILOTO.md`](GUIA_PILOTO.md). En corto:

```bash
git clone https://github.com/JhonatanGC12/sistema_gestion_cafetera.git
cd sistema_gestion_cafetera
dotnet tool restore
Seed__CargarCatalogo=true dotnet run --launch-profile http   # PowerShell: $env:Seed__CargarCatalogo="true"
# Interfaz: http://localhost:5172/    Documentación de la API: http://localhost:5172/docs
dotnet test sistema_gestion_cafetera.csproj
```
