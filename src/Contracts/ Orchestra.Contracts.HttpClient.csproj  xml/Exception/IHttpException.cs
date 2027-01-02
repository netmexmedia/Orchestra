namespace Orchestra.Contracts.HttpClient.Exception;

public interface IHttpException
{
    IResponse Response { get; }
}