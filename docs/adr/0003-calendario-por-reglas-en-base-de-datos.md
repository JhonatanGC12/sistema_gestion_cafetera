# 0003 · Calendario de fertilización guiado por reglas en la base de datos

**Estado:** Aceptada

## Contexto
Los insumos, los días y las cantidades del calendario los define el stakeholder agrónomo y pueden cambiar. Hardcodearlos en el código obligaría a recompilar y volver a desplegar con cada ajuste.

## Decisión
Las reglas (`ReglaFertilizacion`: tipo de cultivo, insumo, días desde la siembra, intervalo, repeticiones y cantidad) y los insumos son datos. El algoritmo (`GeneradorCalendario`) es una función pura que las convierte en fechas y cantidades. El catálogo inicial vive en `Infrastructure/Seed/CatalogoFertilizacion.json` y se carga de forma idempotente con `Seed:CargarCatalogo=true`.

## Consecuencias
- Cambiar el calendario es editar datos, no código; el algoritmo se prueba aparte con casos de fechas y cantidades.
- El catálogo actual es **de demostración**: los valores no son una recomendación agronómica. Reemplazarlo con el caso maestro del stakeholder está en [`BACKLOG_PENDIENTE.md`](../BACKLOG_PENDIENTE.md).
- Las reglas se unen al cultivo por el texto del tipo de cultivo: un tipo sin reglas produce un calendario vacío, no un error.
