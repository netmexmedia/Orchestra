namespace Orchestra.Component.HttpKernel.Exception;

public class HttpException(
    int statusCode,
    string message,
    System.Exception? inner = null,
    IReadOnlyDictionary<string, string>? headers = null)
    : System.Exception(message, inner), IHttpKernelException
{
    public int StatusCode { get; } = statusCode;
    public IReadOnlyDictionary<string, string> Headers { get; } = headers ?? new Dictionary<string, string>();
}