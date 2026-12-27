using Orchestra.Component.HttpKernel.Exception;

namespace Orchestra.Component.Webhook.Exception;

public class InvalidWebhookPayloadException(string message, System.Exception? innerException = null)
    : BadRequestHttpException(message, innerException), IWebhookException;