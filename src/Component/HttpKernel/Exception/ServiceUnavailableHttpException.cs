using System.Globalization;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Exception;

public class ServiceUnavailableHttpException(int? retryAfterSeconds = null, string message = "Service Unavailable.", System.Exception? inner = null)
    : HttpException(
        HttpStatusCodes.ServiceUnavailable,
        message,
        inner,
        headers: retryAfterSeconds.HasValue
            ? new Dictionary<string, string>
            {
                [HttpKernelHeaders.RetryAfter] = retryAfterSeconds.Value.ToString(CultureInfo.InvariantCulture)
            }
            : null);