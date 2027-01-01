using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Contracts.Webhook.Exception;

namespace Orchestra.Component.Webhook.Exception;

public class InvalidWebhookPayloadException(string message, System.Exception? innerException = null)
    : BadRequestHttpException(message, innerException), IWebhookException;