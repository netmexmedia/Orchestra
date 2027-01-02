using Orchestra.Contracts.HttpClient;
using Orchestra.Contracts.HttpClient.Exception;

namespace Orchestra.Component.HttpClient.Exception;

public sealed class ClientException : HttpException, IClientException
{
    public ClientException(IResponse response, int statusCode, string? message = null, System.Exception? innerException = null)
        : base(response, statusCode, message ?? $"HTTP {statusCode} returned for \"{response.GetInfo("url")}\".", innerException)
    {
    }
}