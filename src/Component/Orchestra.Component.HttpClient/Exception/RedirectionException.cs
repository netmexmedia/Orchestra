using Orchestra.Contracts.HttpClient;
using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient.Exception;

public sealed class RedirectionException : HttpException, IRedirectionException
{
    public RedirectionException(IResponse response, int statusCode, string? message = null, System.Exception? innerException = null)
        : base(response, statusCode, message ?? $"HTTP {statusCode} redirection returned for \"{response.GetInfo("url")}\".", innerException)
    {
    }
}