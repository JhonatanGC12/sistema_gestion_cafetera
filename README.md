# sistema_gestion_cafetera
Sistema de Gestión de Cultivos Cafeteros (Aplicativo Medido Guía Cafetera)

## Documentación

| Documento | Para qué |
|---|---|
| [`docs/GUIA_PILOTO.md`](docs/GUIA_PILOTO.md) | Ejecutar la API, cargar datos demo, WhatsApp y despacho diario |
| [`docs/GUIA_CONSUMO_API.md`](docs/GUIA_CONSUMO_API.md) | Contrato práctico de la API para construir la interfaz |
| [`docs/PROTECCION_DE_RAMAS.md`](docs/PROTECCION_DE_RAMAS.md) | Protección de `develop`/`main`, plantilla de PR, enlace Jira–GitHub |
| [`docs/PUERTA_DE_CALIDAD.md`](docs/PUERTA_DE_CALIDAD.md) | Cómo comprobar que CI bloquea PR con pruebas rotas |
| [`docs/ARQUITECTURA.md`](docs/ARQUITECTURA.md) | Diagramas C4 (niveles 1 y 2), capas, modelo de datos y flujos |
| [`docs/adr/`](docs/adr/README.md) | Decisiones de arquitectura (ADR) |
| [`docs/BACKLOG_PENDIENTE.md`](docs/BACKLOG_PENDIENTE.md) | Lo que falta, priorizado |
| [`docs/CASO_MAESTRO.md`](docs/CASO_MAESTRO.md) | Caso de prueba maestro: fuente, supuestos y límites |
| [`docs/RELEASE_NOTES_v1.0.0.md`](docs/RELEASE_NOTES_v1.0.0.md) | Notas de la versión 1.0.0 |

## Arranque rápido

```bash
dotnet tool restore
Seed__CargarCatalogo=true dotnet run     # primera vez: crea la BD y carga datos demo
dotnet test sistema_gestion_cafetera.csproj
```

Documentación interactiva en `http://localhost:5172/docs` (solo Development).

## Interfaz web

La API sirve una interfaz sencilla en la raíz: abre `http://localhost:5172/` con la API en marcha. Está hecha con HTML, CSS y JavaScript sin dependencias (carpeta `wwwroot/`), así que no requiere instalar nada más. Permite guardar el teléfono de contacto, registrar, editar y borrar fincas y cultivos, ver el calendario de fertilización y anotar el historial de aplicaciones. Sin conexión a internet solo permite consultar (RNF-02).

La lógica pura de la interfaz (`wwwroot/logica.js`) tiene pruebas con Node: `node --test Tests/Interfaz/logica.test.mjs`. Las pruebas de .NET comprueban que `wwwroot` se sirve y que la API no se ve afectada.

