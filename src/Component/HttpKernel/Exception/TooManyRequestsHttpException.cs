namespace Orchestra.Component.HttpKernel.Exception;

public class TooManyRequestsHttpException(int retryAfterSeconds, string message = "Too Many Requests.")
    : System.Exception(message)
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;
}