using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Contracts.Webhook.Exception;

namespace Orchestra.Component.Webhook.Exception;

public class WebhookParserNotFoundException(string webhookType)
    : NotFoundHttpException($"No webhook parser registered for type '{webhookType}'."), IWebhookException
{
    public string WebhookType { get; } = webhookType;
}