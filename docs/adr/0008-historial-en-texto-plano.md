# 0008 · Historial de labores en texto plano con formato validado

**Estado:** Aceptada

## Contexto
RN-04 pide un historial de labores en texto plano, sin PDF ni gráficas, con la forma «Día X: Se aplicó Y». Debe ser sencillo de escribir desde un celular.

## Decisión
Cada registro es una línea de texto que la API valida con la expresión `^\s*Día [0-9]+: Se aplicó \S.*$`; si no cumple, responde 400 y no guarda nada. La interfaz arma la línea a partir de dos campos (día y qué se aplicó) para que el caficultor no tenga que recordar el formato.

## Consecuencias
- Es fácil de leer, exportar y probar (TC-HIS-001 a 003).
- El texto no es consultable por insumo ni por fecha; si se quisiera analizar el historial habría que estructurarlo.
