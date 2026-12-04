namespace MessagingService.Domain.Constants;

public static class MessageQueues
{
    public const string Email = "email.send";
    public const string EmailError = "email.send_erro";
    public const string WhatsApp = "whatsapp.send";
    public const string Sms = "sms.send";
    public const string Push = "push.send";
    public const string Telegram = "telegram.send";
    public const string Discord = "discord.send";
    public const string Webhook = "webhook.send";
}
