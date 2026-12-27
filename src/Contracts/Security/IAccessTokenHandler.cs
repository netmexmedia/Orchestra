namespace Orchestra.Contracts.Security;

public interface IAccessTokenHandler
{
    Task<string> GetUserIdentifierFromAsync(string accessToken, CancellationToken cancellationToken = default);
}