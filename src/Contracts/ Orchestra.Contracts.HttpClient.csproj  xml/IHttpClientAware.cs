namespace Orchestra.Contracts.HttpClient;

public interface IHttpClientAware
{
    void SetHttpClient(IHttpClient httpClient);
}