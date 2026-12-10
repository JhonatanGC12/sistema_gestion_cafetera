# 0002 · Arquitectura en capas con interfaces en `Core`

**Estado:** Aceptada

## Contexto
Tres personas trabajan en paralelo sobre la misma API (backend, datos y calidad). Se necesitaba que cada parte pudiera cambiar y probarse sin esperar a las demás, y que las pruebas no llamaran a Meta ni a una base real.

## Decisión
Controladores delgados, servicios con la lógica de negocio y repositorios con el acceso a datos. Los contratos (`I...Service`, `I...Repository`, `IWhatsAppService`) viven en `Core/Interfaces`; solo `Infrastructure` conoce EF Core y la API de Meta. Detalle en [`docs/ARQUITECTURA.md`](../ARQUITECTURA.md).

## Consecuencias
- Las pruebas de servicios usan repositorios y WhatsApp falsos; las de API usan una base temporal.
- Cada subtarea de Jira cae en una carpeta concreta, lo que redujo los conflictos entre ramas.
- Hay más archivos y más interfaces de las que un sistema tan pequeño exigiría; se aceptó a cambio de poder probar por partes.
