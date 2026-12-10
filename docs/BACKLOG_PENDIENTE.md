# Backlog pendiente después de la v1.0.0

Lo que **no** está hecho o no está comprobado, en el orden en que conviene atacarlo. La prioridad es una propuesta del equipo de desarrollo: la confirma el Product Owner. Las claves SDGCC remiten a las subtareas de Jira.

## Prioridad alta · sin esto no hay piloto real

| # | Pendiente | Por qué importa | Jira |
|---|---|---|---|
| 1 | Obtener el **caso de prueba maestro** del stakeholder, llenar `Tests/CasoMaestro/caso_maestro.json` y quitar el `Skip` de `CasoMaestroTests` | Es la única forma de comprobar que el algoritmo coincide con la realidad agronómica (RNF-03). Hoy esa prueba se omite a propósito | SDGCC-55, 60 |
| 2 | Reemplazar el **catálogo de demostración** (`Infrastructure/Seed/CatalogoFertilizacion.json`) por los insumos, días y cantidades reales | Los valores actuales no son recomendación agronómica | SDGCC-55, 58 |
| 3 | Pasar de texto libre a **plantillas de WhatsApp aprobadas por Meta** y completar `EnviarPlantillaAsync` con parámetros | Meta solo entrega texto libre dentro de las 24 horas posteriores a que el usuario escribió; los avisos que inicia el sistema exigen plantilla | SDGCC-84 |
| 4 | **Prueba real con 2 o 3 caficultores** y registro de resultados | El envío a un celular real y la comprensión del calendario no están verificados (RF-03, RNF-01) | SDGCC-83 |

## Prioridad media

| # | Pendiente | Detalle | Jira |
|---|---|---|---|
| 5 | **Autenticación y varios usuarios** | La API no tiene inicio de sesión (el contrato no lo define) y la interfaz usa el primer usuario registrado | sin subtarea |
| 6 | **Despacho diario automático** | Hoy depende de una tarea del sistema operativo (ver `docs/GUIA_PILOTO.md`); un servicio en segundo plano o el programador del hosting lo haría parte del sistema | sin subtarea |
| 7 | Criterios de aceptación de la interfaz y pruebas de navegador | La interfaz se probó a mano y con un navegador contra una API simulada; falta una verificación aceptada por QA | SDGCC-75 |
| 8 | Paso de CI para la interfaz (por ejemplo `node --check` y `node --test Tests/Interfaz/logica.test.mjs`) | Hoy el CI no corre las pruebas de Node | SDGCC-76 |
| 9 | **Despliegue**: servidor, base persistente, HTTPS y orígenes CORS | Hoy se ejecuta en el computador del equipo | sin subtarea |

## Prioridad baja

| # | Pendiente | Detalle |
|---|---|---|
| 10 | Baja de usuarios | La API ofrece alta, consulta y actualización, pero no borrado |
| 11 | Medir cobertura de código | Los números de pruebas del proyecto se basan en casos, no en cobertura |
| 12 | Estructurar el historial | Hoy es texto plano (ADR 0008); no se puede consultar por insumo ni por fecha |

## Fuera del alcance acordado

Precios o presupuesto en el calendario (CA-02), informes en PDF o gráficas del historial (CA-04). No son pendientes: el taller los excluyó.
