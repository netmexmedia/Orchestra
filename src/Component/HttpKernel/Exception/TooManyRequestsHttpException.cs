namespace Orchestra.Component.HttpKernel.Exception;

public class TooManyRequestsHttpException(int retryAfterSeconds, string message = "Too Many Requests.")
    : HttpException(
        429,
        message,
        headers: new Dictionary<string, string> { [HttpKernelHeaders.RetryAfter] = retryAfterSeconds.ToString() })
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}