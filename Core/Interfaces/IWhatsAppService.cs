namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface IWhatsAppService
    {
        // Enviar un mensaje de texto plano
        Task<bool> EnviarMensajeTextoAsync(string numeroDestino, string mensaje);

        // Igual que EnviarMensajeTextoAsync pero devuelve el id que Meta asigna al mensaje ("wamid...").
        // Ese id es lo que luego trae el webhook-estado para saber a qué notificación corresponde
        // cada confirmación (SDGCC-89). Devuelve "" si Meta aceptó el mensaje pero no mandó id.
        // Lanza excepción si Meta lo rechaza o no hay red (igual que EnviarMensajeTextoAsync).
        Task<string> EnviarMensajeTextoConIdAsync(string numeroDestino, string mensaje);

        // Enviar una plantilla pre-aprobada por Meta (útil para las notificaciones programadas)
        Task<bool> EnviarPlantillaAsync(string numeroDestino, string nombrePlantilla, string idioma = "es");

        // Validar el token de seguridad cuando Meta intente conectar tu Webhook
        bool VerificarTokenWebhook(string mode, string token);
    }
}
