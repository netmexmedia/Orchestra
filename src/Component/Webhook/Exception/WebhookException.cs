using Orchestra.Contracts.Webhook.Exception;

namespace Orchestra.Component.Webhook.Exception;

public class WebhookException(string message, System.Exception? innerException = null)
    : System.Exception(message, innerException), IWebhookException;