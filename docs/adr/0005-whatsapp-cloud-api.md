# 0005 · WhatsApp Cloud API de Meta con confirmación por webhook firmado

**Estado:** Aceptada, con plantillas pendientes

## Contexto
Los caficultores usan WhatsApp a diario; es el canal que pide el objetivo del proyecto. Meta ofrece la Cloud API, con un número de prueba gratuito para desarrollo.

## Decisión
Un cliente `WhatsAppService` envía los mensajes con las credenciales de variables de entorno (`.env`, ignorado por Git). El estado de entrega vuelve por `POST /api/v1/notificaciones/webhook-estado`; cuando hay `WhatsApp__AppSecret` se valida la firma de Meta. Los estados guardados son `Pendiente`, `Enviado`, `Entregado`, `Leido` y `Fallido`, y solo pueden avanzar.

## Consecuencias
- Hoy el despacho envía **texto libre**, que Meta solo entrega dentro de las 24 horas posteriores a que el usuario escribió al número. Para avisos que inicia el sistema, Meta exige **plantillas aprobadas**. Está en el backlog (decisión de financiamiento SDGCC-84).
- Meta cobra por mensaje según categoría y país; la guía `docs/GUIA_PILOTO.md` indica dónde revisar las tarifas vigentes.
- Un número de prueba solo escribe a destinatarios registrados en el panel de Meta.
