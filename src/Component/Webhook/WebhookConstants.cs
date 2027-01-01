namespace Orchestra.Component.Webhook;

public static class WebhookConstants
{
    public const string DefaultType = "default";
    public const string HubSignature256Header = "X-Hub-Signature-256";
    public const string SignatureHeader = "X-Signature";
    public const string ContentTypeHeader = "Content-Type";
    public const string Sha256Prefix = "sha256=";

    public const string SecretEnvPrefix = "WEBHOOK_SECRET_";
    public const string DefaultSecretEnv = "WEBHOOK_SECRET";

    public const string TypeProperty = "type";
    public const string EventProperty = "event";
    public const string IdProperty = "id";

    public const int AcceptedStatusCode = 202;
    public const int RejectedStatusCode = 406;
}