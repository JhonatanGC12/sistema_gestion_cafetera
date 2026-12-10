# Caso de prueba maestro (SDGCC-55, RNF-03)

El caso maestro comprueba que el calendario que calcula el sistema coincide **fila por fila** con un calendario esperado calculado aparte. Está en `Tests/CasoMaestro/caso_maestro.json` y lo ejecuta `CasoMaestroTests`.

## De dónde salen los datos

El stakeholder del proyecto entregó los datos del caso desde Cenicafé, el centro de investigación de la Federación Nacional de Cafeteros de Colombia, a través de su publicación técnica sobre el plan de fertilización para la etapa de levante del café:

> Sadeghian, S. y González, H. (2012). *Alternativas generales de fertilización para cafetales en la etapa de levante*. Avance Técnico No. 423, Cenicafé, Federación Nacional de Cafeteros de Colombia. [Documento](https://publicaciones.cenicafe.org/index.php/avances_tecnicos/article/download/494/548/508)

Según esa publicación, el plan empieza entre el primer y el segundo mes después de la siembra y se repite cada tres o cuatro meses. Su ejemplo tiene cinco aplicaciones, a los 2, 6, 10, 14 y 18 meses, en gramos por planta:

| Meses desde la siembra | Aplicación (g por planta) |
| --- | --- |
| 2 | 20 g de mezcla urea:DAP (3:2) |
| 6 | 20 g de urea |
| 10 | 40 g de mezcla urea:DAP:KCl (3:1,5:1) y, por separado, 2 g de óxido de magnesio |
| 14 | 30 g de urea |
| 18 | 60 g de mezcla urea:DAP:KCl (3:1:1,5) y, por separado, 3 g de óxido de magnesio |

Este plan encaja con el algoritmo del sistema porque todas las fechas se cuentan desde la siembra.

## Decisiones del equipo

- **1 mes = 30 días.** El sistema cuenta en días; los meses de la publicación se convirtieron a 60, 180, 300, 420 y 540 días.
- **Fechas del ejemplo.** Siembra el 1 de diciembre de 2026, edad 0 meses y «hoy» el 10 de diciembre de 2026. Las eligió el equipo; no vienen de la publicación.
- **Cantidad por planta.** El sistema guarda una sola cantidad por aplicación y no la multiplica por el número de plantas.
- **El esperado se calculó a mano** (fecha de siembra más los días de cada regla), sin usar el algoritmo del sistema.
- La publicación ofrece variantes con otros fertilizantes (Kieserita, Nitromag); no se incluyeron.
- En una tabla de la publicación el total de la primera aplicación aparece como 21 g y en el texto como 20 g; se usó el texto.

## Límites

- Es un plan para cafetales **en levante** (primeros 18 meses). Para cafetales en producción, Cenicafé recomienda en general dos aplicaciones al año, excepcionalmente tres, al comenzar las lluvias, y las dosis dependen del análisis de suelo (Sadeghian, 2021, *Nutrición de cafetales*). Ese esquema no se calcula con días fijos desde la siembra y el sistema no lo cubre.
- Es una referencia pública, no la validación de un agrónomo del proyecto. El catálogo de demostración (`Infrastructure/Seed/CatalogoFertilizacion.json`) sigue siendo provisional.
