# 0004 · Avisos despachados por un endpoint que se invoca una vez al día

**Estado:** Aceptada

## Contexto
Cada evento del calendario genera dos avisos: una semana antes y el mismo día (RN-03). Hay que enviarlos aunque el sistema o el celular hayan estado sin señal (RNF-01). El contrato de la API define `POST /api/v1/notificaciones/despachar` como el punto de entrada.

## Decisión
Al registrar un cultivo se guardan los avisos como `Pendiente` con su fecha programada. Una tarea del sistema operativo (cron en Linux, Programador de tareas en Windows) llama al endpoint una vez al día. El despacho envía todo lo pendiente con fecha de hoy **o anterior**; si WhatsApp falla, el aviso sigue `Pendiente` y se reintenta en el siguiente despacho.

## Consecuencias
- No hay un proceso en segundo plano que mantener ni un planificador que depurar.
- Si un día no se invoca, no se pierde nada: el siguiente envía también los atrasados.
- La API no se programa sola: quien despliega debe configurar la tarea (ver `docs/GUIA_PILOTO.md`). Un servicio en segundo plano queda como mejora.
