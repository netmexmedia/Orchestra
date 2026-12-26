namespace Orchestra.Component.Mailer;

public static class MailerConstants
{
    public const string DefaultDsn = "log://default";
    public const string NullSchemePrefix = "null://";
    public const string LogSchemePrefix = "log://";
    public const string SmtpScheme = "smtp";
    public const string SmtpsScheme = "smtps";

    public const int DefaultSmtpPort = 587;
    public const int ImplicitTlsSmtpPort = 465;
}