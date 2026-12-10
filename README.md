# sistema_gestion_cafetera
Sistema de Gestión de Cultivos Cafeteros (Aplicativo Medido Guía Cafetera)

## Documentación

| Documento | Para qué |
|---|---|
| [`docs/GUIA_PILOTO.md`](docs/GUIA_PILOTO.md) | Ejecutar la API, cargar datos demo, WhatsApp y despacho diario |
| [`docs/GUIA_CONSUMO_API.md`](docs/GUIA_CONSUMO_API.md) | Contrato práctico de la API para construir la interfaz |
| [`docs/PROTECCION_DE_RAMAS.md`](docs/PROTECCION_DE_RAMAS.md) | Protección de `develop`/`main`, plantilla de PR, enlace Jira–GitHub |
| [`docs/PUERTA_DE_CALIDAD.md`](docs/PUERTA_DE_CALIDAD.md) | Cómo comprobar que CI bloquea PR con pruebas rotas |

## Arranque rápido

```bash
dotnet tool restore
Seed__CargarCatalogo=true dotnet run     # primera vez: crea la BD y carga datos demo
dotnet test sistema_gestion_cafetera.csproj
```

Documentación interactiva en `http://localhost:5172/docs` (solo Development).

