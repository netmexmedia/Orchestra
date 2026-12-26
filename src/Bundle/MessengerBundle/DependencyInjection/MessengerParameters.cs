namespace Orchestra.Bundle.MessengerBundle.DependencyInjection;

public static class MessengerParameters
{
    public const string Alias = "messenger";
    public const string MailerDsn = "messenger.mailer_dsn";
    public const string ChatWebhookDsn = "messenger.chat_webhook_dsn";

    public const string MailerDsnConfigKey = "mailer_dsn";
    public const string ChatWebhookDsnConfigKey = "chat_webhook_dsn";

    public const string MailerDsnEnvVar = "MAILER_DSN";
    public const string ChatWebhookDsnEnvVar = "CHAT_WEBHOOK_DSN";
    public const string DefaultMailerDsn = "log://default";
}