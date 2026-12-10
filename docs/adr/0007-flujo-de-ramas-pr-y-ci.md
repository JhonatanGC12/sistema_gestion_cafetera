# 0007 · Flujo de ramas con Pull Request, revisión y CI obligatorios

**Estado:** Aceptada

## Contexto
El contrato del equipo establece que los cambios enviados a `develop` o `main` sin Pull Request ni revisión se revierten. Tres personas editan el mismo código y las evidencias de Jira deben enlazar con los commits.

## Decisión
Flujo `main` ← `develop` ← `feature/SDGCC-NN`. Todo cambio entra por Pull Request a `develop` con una aprobación de otro integrante y el check **Compilar y probar** (restaurar, compilar, verificar que no haya migraciones pendientes y correr las pruebas). `main` solo recibe fusiones desde `develop` y la versión se etiqueta allí. El nombre de la rama y el commit llevan la clave de Jira.

## Consecuencias
- Cada cambio quedó con autor, revisor y resultado de CI visibles; la trazabilidad se puede reconstruir desde Git.
- Una configuración incompleta cuesta tiempo: en el proyecto hubo un PR abierto contra la rama equivocada y `main` y `develop` divergieron una vez.
- Recomendación vigente: dejar `develop` como rama por defecto del repositorio y proteger también `main`.
