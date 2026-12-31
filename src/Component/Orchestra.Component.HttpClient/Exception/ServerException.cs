using Orchestra.Contracts.HttpClient;
using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient.Exception;

public sealed class ServerException : HttpException, IServerException
{
    public ServerException(IResponse response, int statusCode, string? message = null, System.Exception? innerException = null)
        : base(response, statusCode, message ?? $"HTTP {statusCode} server error returned for \"{response.GetInfo("url")}\".", innerException)
    {
    }
}