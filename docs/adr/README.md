# Registro de decisiones de arquitectura (ADR)

Cada archivo recoge una decisión que moldea el sistema: qué problema había, qué se eligió y qué consecuencias trae.
Formato: Contexto, Decisión, Consecuencias. Estado: **Aceptada** significa que está en el código de `main`.

| N.º | Decisión | Estado |
|---|---|---|
| [0001](0001-stack-dotnet-sqlite.md) | Backend en C#/.NET con SQLite y Entity Framework Core | Aceptada |
| [0002](0002-arquitectura-en-capas.md) | Arquitectura en capas con interfaces en `Core` | Aceptada |
| [0003](0003-calendario-por-reglas-en-base-de-datos.md) | Calendario de fertilización guiado por reglas en la base de datos | Aceptada |
| [0004](0004-despacho-diario-por-endpoint.md) | Avisos despachados por un endpoint que se invoca una vez al día | Aceptada |
| [0005](0005-whatsapp-cloud-api.md) | WhatsApp Cloud API de Meta con confirmación por webhook firmado | Aceptada, con plantillas pendientes |
| [0006](0006-interfaz-estatica-en-la-api.md) | Interfaz web estática servida por la propia API | Aceptada |
| [0007](0007-flujo-de-ramas-pr-y-ci.md) | Flujo de ramas con Pull Request, revisión y CI obligatorios | Aceptada |
| [0008](0008-historial-en-texto-plano.md) | Historial de labores en texto plano con formato validado | Aceptada |
