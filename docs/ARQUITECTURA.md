# Arquitectura de Guía Cafetera

Diagramas en formato C4 (niveles 1 y 2) con Mermaid: GitHub los dibuja directamente al abrir este archivo.
Las decisiones que explican estas formas están en [`docs/adr/`](adr/README.md).

## Nivel 1 · Contexto del sistema

Quién usa el sistema y con qué sistemas externos habla.

```mermaid
flowchart LR
    caficultor(["Caficultor<br/>registra fincas y cultivos,<br/>consulta el calendario<br/>y recibe avisos"])
    sistema["Guía Cafetera<br/>calcula el calendario de fertilización,<br/>programa avisos y guarda el historial"]
    meta["WhatsApp Cloud API (Meta)<br/>entrega los mensajes<br/>e informa su estado"]
    tarea["Tarea programada del sistema operativo<br/>pide el despacho una vez al día"]

    caficultor -->|"usa desde el navegador (HTTPS)"| sistema
    tarea -->|"POST /notificaciones/despachar"| sistema
    sistema -->|"envía los recordatorios"| meta
    meta -->|"avisa entregado o leído (webhook)"| sistema
    meta -->|"WhatsApp"| caficultor
```

## Nivel 2 · Contenedores

Qué se ejecuta y dónde. La interfaz web son archivos estáticos que sirve la propia API, así que en tiempo de ejecución hay **un solo proceso**.

```mermaid
flowchart TB
    subgraph navegador["Navegador del caficultor"]
        ui["Interfaz web<br/>HTML, CSS y JavaScript sin dependencias<br/>(carpeta wwwroot)"]
    end

    subgraph servidor["Servidor · un proceso ASP.NET Core (.NET 10)"]
        estaticos["Archivos estáticos<br/>UseDefaultFiles + UseStaticFiles"]
        api["API REST /api/v1<br/>Controllers, Application, Infrastructure"]
        db[("SQLite<br/>sistema_cafetero.db<br/>migraciones de EF Core")]
    end

    meta["WhatsApp Cloud API (Meta)"]
    tarea["Tarea programada del SO"]

    ui -->|"GET /"| estaticos
    ui -->|"JSON sobre HTTPS"| api
    api -->|"EF Core"| db
    api -->|"HTTPS (token de acceso)"| meta
    meta -->|"webhook con firma"| api
    tarea -->|"POST despachar, 1 vez al día"| api
```

## Capas del código (zoom del contenedor API)

| Carpeta | Responsabilidad |
|---|---|
| `Controllers/` | Reciben la petición HTTP, validan el formato y devuelven el código de estado del contrato |
| `Application/Services/` | Reglas de negocio: registrar cultivos, generar el calendario, programar y despachar avisos, validar el historial |
| `Application/Calendario/` | Algoritmo puro que convierte reglas de fertilización en fechas y cantidades |
| `Core/Entities`, `Core/DTOs`, `Core/Interfaces`, `Core/Common` | Modelo del dominio, formas de entrada y salida, contratos entre capas y constantes (estados, unidades) |
| `Infrastructure/Data/` | `AppDbContext` y repositorios de EF Core sobre SQLite |
| `Infrastructure/Migrations/` | Historia del esquema de la base |
| `Infrastructure/External/` | Cliente de WhatsApp, validación de la firma y lectura del webhook |
| `Infrastructure/Seed/` | Catálogo de insumos y reglas que se carga con `Seed:CargarCatalogo=true` |
| `wwwroot/` | La interfaz web |
| `Tests/` | Pruebas xUnit de API, servicios y algoritmo, y pruebas Node de la lógica de la interfaz |

La regla de dependencia: los controladores llaman a servicios por su interfaz, los servicios llaman a repositorios y al servicio de WhatsApp por su interfaz, y solo `Infrastructure` conoce EF Core y la API de Meta. Por eso las pruebas reemplazan WhatsApp por un falso y usan una base temporal.

## Modelo de datos

```mermaid
erDiagram
    USUARIO ||--o{ FINCA : tiene
    FINCA ||--o{ CULTIVO_LOTE : contiene
    CULTIVO_LOTE ||--o{ EVENTO_CALENDARIO : genera
    CULTIVO_LOTE ||--o{ REGISTRO_HISTORIAL : anota
    EVENTO_CALENDARIO ||--o{ NOTIFICACION : programa
    INSUMO ||--o{ REGLA_FERTILIZACION : usa
    INSUMO ||--o{ EVENTO_CALENDARIO : "se aplica en"

    USUARIO {
        int IdUsuario PK
        string TelefonoContacto
    }
    FINCA {
        int IdFinca PK
        int IdUsuario FK
        string Nombre
        string Ubicacion
    }
    CULTIVO_LOTE {
        int IdCultivo PK
        int IdFinca FK
        string TipoCultivo
        int EdadCultivo
        date FechaSiembra
        string EstadoSalud
    }
    REGLA_FERTILIZACION {
        int IdRegla PK
        string TipoCultivo
        int IdInsumo FK
        int DiasDesdeSiembra
        int IntervaloDias
        int Repeticiones
        float CantidadAplicar
    }
    INSUMO {
        int IdInsumo PK
        string NombreDescripcion
        string UnidadMedida
    }
    EVENTO_CALENDARIO {
        int IdEvento PK
        int IdCultivo FK
        int IdInsumo FK
        date FechaRecomendada
        float CantidadAplicar
    }
    NOTIFICACION {
        int IdNotificacion PK
        int IdEvento FK
        date FechaProgramada
        string EstadoEnvio
        string IdMensajeProveedor
    }
    REGISTRO_HISTORIAL {
        int IdHistorial PK
        int IdCultivo FK
        string DescripcionTexto
    }
```

`REGLA_FERTILIZACION` se une con el cultivo por el texto de `TipoCultivo` (con índice), no por llave foránea: así el catálogo se cambia sin tocar los cultivos ya registrados.
Notas del modelo: `Notificacion` también guarda `FechaEstado` y `DetalleError`; `ReglaFertilizacion` tiene un rango de edad (`EdadMinimaMeses`, `EdadMaximaMeses`).

## Flujos principales

### Registrar un cultivo (RF-01, RF-02, RF-03)

```mermaid
sequenceDiagram
    actor C as Caficultor
    participant UI as Interfaz web
    participant A as API
    participant D as SQLite
    C->>UI: tipo, edad y fecha de siembra
    UI->>A: POST /fincas/{id}/cultivos
    A->>A: valida los 3 datos obligatorios
    A->>D: guarda el cultivo (estado Sano)
    A->>D: lee las reglas del tipo de cultivo
    A->>D: guarda los eventos del calendario
    A->>D: programa 2 avisos por evento (7 días antes y el mismo día)
    A-->>UI: 201 con el cultivo
    UI->>A: GET /cultivos/{id}/calendario
    A-->>UI: fechas, insumos y cantidades
```

### Despacho diario y confirmación de entrega (RF-03, RNF-01)

```mermaid
sequenceDiagram
    participant T as Tarea del SO
    participant A as API
    participant D as SQLite
    participant W as WhatsApp (Meta)
    T->>A: POST /notificaciones/despachar
    A->>D: avisos Pendientes con fecha programada de hoy o anterior
    loop cada aviso
        A->>W: envía el texto al teléfono del usuario
        alt Meta acepta
            W-->>A: id del mensaje
            A->>D: marca Enviado y guarda el id
        else falla o no hay red
            A->>D: queda Pendiente y se reintenta en el siguiente despacho
        end
    end
    W->>A: POST /notificaciones/webhook-estado (firmado)
    A->>D: actualiza a Entregado, Leído o Fallido
```
