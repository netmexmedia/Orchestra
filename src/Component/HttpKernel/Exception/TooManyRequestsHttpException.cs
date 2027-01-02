using System.Globalization;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class TooManyRequestsHttpException(
    int retryAfterSeconds,
    string message = "Too Many Requests.",
    System.Exception? inner = null)
    : HttpException(
        HttpStatusCodes.TooManyRequests,
        message,
        inner,
        headers: new Dictionary<string, string>
        {
            [HttpKernelHeaders.RetryAfter] = retryAfterSeconds.ToString(CultureInfo.InvariantCulture)
        })
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}