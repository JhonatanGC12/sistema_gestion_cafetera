# 0006 · Interfaz web estática servida por la propia API

**Estado:** Aceptada (9 de diciembre de 2026)

## Contexto
La restricción RNF-02 (no avanzar la creación de una finca sin red) solo puede cumplirse desde una interfaz. Quedaba poco tiempo y el stack no definía tecnología de front. Opciones evaluadas: una SPA con Vite en una carpeta `front/`, una SPA en repositorio aparte, o páginas servidas por la API.

## Decisión
HTML, CSS y JavaScript sin dependencias en `wwwroot/`, servidos por la API con `UseDefaultFiles` y `UseStaticFiles`. La lógica pura (formatos, validaciones, mensajes de error) está separada en `wwwroot/logica.js` para probarla con Node.

## Consecuencias
- Un solo repositorio, un solo flujo de PR y el mismo CI; sin `npm`, sin compilación del front y sin CORS (mismo origen).
- La interfaz es sencilla: cuatro pantallas y sin framework. Si crece, conviene migrar a una SPA.
- Sin conexión la interfaz bloquea las escrituras y avisa (RNF-02). La API no puede saber si el dispositivo tiene red; esa regla se cumple solo en el cliente.
- La interfaz toma el primer usuario registrado: no hay inicio de sesión (ver backlog).
