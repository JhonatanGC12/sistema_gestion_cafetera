namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface IWhatsAppService
    {
        // Enviar un mensaje de texto plano
        Task<bool> EnviarMensajeTextoAsync(string numeroDestino, string mensaje);

        // Enviar una plantilla pre-aprobada por Meta (útil para las notificaciones programadas)
        Task<bool> EnviarPlantillaAsync(string numeroDestino, string nombrePlantilla, string idioma = "es");

        // Validar el token de seguridad cuando Meta intente conectar tu Webhook
        bool VerificarTokenWebhook(string mode, string token);
    }
}
