using Orchestra.Component.HttpKernel.Exception;
using Orchestra.Contracts.Webhook.Exception;

namespace Orchestra.Component.Webhook.Exception;

public class RejectWebhookException(
    int statusCode,
    string message,
    System.Exception? innerException = null)
    : HttpException(statusCode, message, innerException), IWebhookException
{
    public RejectWebhookException(string message, System.Exception? innerException = null)
        : this(WebhookConstants.RejectedStatusCode, message, innerException)
    {
    }
}