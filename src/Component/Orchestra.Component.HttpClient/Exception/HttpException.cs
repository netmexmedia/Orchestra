using Orchestra.Contracts.HttpClient;
using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient.Exception;

public abstract class HttpException : System.Exception, IHttpException
{
    public IResponse Response { get; }

    public int StatusCode { get; }

    protected HttpException(IResponse response, int statusCode, string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
        Response = response ?? throw new ArgumentNullException(nameof(response));
        StatusCode = statusCode;
    }
}